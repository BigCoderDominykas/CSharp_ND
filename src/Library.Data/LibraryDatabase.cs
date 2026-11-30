using System.Data.Common;
using System.Globalization;
using Library.Core.Exceptions;
using Library.Core.Models;
using Library.Core.Services;
using Library.Data.Records;
using Microsoft.EntityFrameworkCore;

namespace Library.Data;

public sealed record MonthlyLoans(int Year, int Month, int Count);
public sealed record BorrowerStats(string Name, int Loans, int LateReturns, Money FinesCharged);

public sealed class LibraryDatabase(string filePath)
{
    private bool _created;

    public string FilePath { get; } = Path.GetFullPath(filePath);

    public void Reset() => Execute("delete the database", db =>
    {
        db.Database.EnsureDeleted();
        _created = false;
        return true;
    });

    // Grazina false, jei duomenu baze dar tuscia
    public bool Load(Catalog catalog, LoanService loans) => Execute("load the library", db =>
    {
        if (!db.Items.Any())
            return false;

        foreach (var record in db.Items.AsNoTracking().OrderBy(i => i.Id))
            catalog.Add(RecordMapper.ToDomain(record));

        foreach (var record in db.Members.AsNoTracking().OrderBy(m => m.Id))
            loans.RestoreMember(RecordMapper.ToDomain(record));

        try
        {
            foreach (var record in db.Loans.AsNoTracking().OrderBy(l => l.BorrowedOn).ThenBy(l => l.Id))
                loans.RestoreLoan(RecordMapper.ToDomain(record, catalog.Get(record.ItemId), loans.GetMember(record.MemberId)));

            foreach (var entry in db.Waitlist.AsNoTracking().OrderBy(w => w.ItemId).ThenBy(w => w.Position))
                loans.RestoreWaitlistEntry(entry.ItemId, loans.GetMember(entry.MemberId));
        }
        catch (ItemNotFoundException ex)
        {
            throw new StorageException($"The database refers to item #{ex.ItemId}, which does not exist.", ex);
        }
        catch (MemberNotFoundException ex)
        {
            throw new StorageException($"The database refers to member #{ex.MemberId}, who does not exist.", ex);
        }

        LoadSettings(db);
        return true;
    });

    public int Save(Catalog catalog, LoanService loans) => Execute("save the library", db =>
    {
        Upsert(db, catalog.Select(item => RecordMapper.ToRecord(item)));
        Upsert(db, loans.Members.Select(member => RecordMapper.ToRecord(member)));
        Upsert(db, loans.AllLoans().Select(loan => RecordMapper.ToRecord(loan)));
        SyncWaitlist(db, loans);
        SaveSetting(db, "DayOffset", LibraryConfig.DayOffset.ToString(CultureInfo.InvariantCulture));
        SaveSetting(db, "Culture", LibraryConfig.Culture.Name);
        return db.SaveChanges();
    });

    public void Log(ActivityType type, string message) => Execute("write to the activity log", db =>
    {
        db.Activity.Add(new ActivityRecord
        {
            LoggedAt = DateTime.Now,
            LibraryDate = LibraryConfig.Today,
            Type = type,
            Message = message,
        });
        return db.SaveChanges();
    });

    public IReadOnlyList<ActivityRecord> RecentActivity(int count) => Execute("read the activity log", db =>
        db.Activity.AsNoTracking().OrderByDescending(a => a.Id).Take(count).ToList());

    public IReadOnlyList<MonthlyLoans> LoansPerMonth() => Execute("count loans per month", db =>
        db.Loans
            .GroupBy(l => new { l.BorrowedOn.Year, l.BorrowedOn.Month })
            .OrderBy(g => g.Key.Year).ThenBy(g => g.Key.Month)
            .Select(g => new MonthlyLoans(g.Key.Year, g.Key.Month, g.Count()))
            .ToList());

    public IReadOnlyList<BorrowerStats> TopBorrowers(int count) => Execute("find the top borrowers", db =>
        db.Members
            .Select(m => new
            {
                m.Name,
                Loans = m.Loans.Count,
                Late = m.Loans.Count(l => l.ReturnedOn > l.DueOn),
                Fines = m.Loans.Sum(l => l.FineCents),
            })
            .Where(x => x.Loans > 0)
            .OrderByDescending(x => x.Loans).ThenBy(x => x.Name)
            .Take(count)
            .AsEnumerable()   // toliau atmintyje, nes Money nera SQL tipas
            .Select(x => new BorrowerStats(x.Name, x.Loans, x.Late, Money.FromCents(x.Fines)))
            .ToList());

    public IReadOnlyList<string> NeverBorrowed() => Execute("find items that were never borrowed", db =>
        db.Items.Where(i => !i.Loans.Any()).OrderBy(i => i.Title).Select(i => i.Title).ToList());

    // "Kind" yra TPH diskriminatorius, klaseje tokios savybes nera
    public IReadOnlyDictionary<string, int> ItemsByKind() => Execute("count items by kind", db =>
        db.Items
            .GroupBy(i => EF.Property<string>(i, "Kind"))
            .Select(g => new { Kind = g.Key, Count = g.Count() })
            .ToDictionary(x => x.Kind, x => x.Count));

    // Visos DB klaidos paverciamos StorageException, kad kvieciantysis neturetu zinoti apie EF ar SQLite
    private T Execute<T>(string action, Func<LibraryDbContext, T> work)
    {
        try
        {
            using var db = new LibraryDbContext(FilePath);
            if (!_created)
            {
                db.Database.EnsureCreated();
                _created = true;
            }
            return work(db);
        }
        catch (StorageException)
        {
            throw;
        }
        // Tik duomenu bazes ir duomenu klaidos. Kitos (pvz. InvalidOperationException) reiskia klaida kode,
        // todel jos neslepiamos po "nepavyko issaugoti" pranesimu.
        catch (Exception ex) when (ex is DbException or DbUpdateException or LibraryException)
        {
            throw new StorageException($"Could not {action}: {ex.GetBaseException().Message}", ex);
        }
    }

    private static void Upsert<TRecord>(LibraryDbContext db, IEnumerable<TRecord> records) where TRecord : class, IRecord
    {
        var set = db.Set<TRecord>();
        var stored = set.ToDictionary(r => r.Id);
        foreach (var record in records)
        {
            if (stored.TryGetValue(record.Id, out var existing))
                db.Entry(existing).CurrentValues.SetValues(record);   // pazymimi tik pasikeite stulpeliai
            else
                set.Add(record);
        }
    }

    private static void SyncWaitlist(LibraryDbContext db, LoanService loans)
    {
        var wanted = loans.WaitlistEntries().ToDictionary(e => (e.ItemId, MemberId: e.Member.Id), e => e.Position);
        foreach (var entry in db.Waitlist.ToList())
        {
            if (wanted.Remove((entry.ItemId, entry.MemberId), out int position))
                entry.Position = position;
            else
                db.Waitlist.Remove(entry);   // narys jau pasiskolino arba eile isnyko
        }

        db.Waitlist.AddRange(wanted.Select(w => new WaitlistRecord { ItemId = w.Key.ItemId, MemberId = w.Key.MemberId, Position = w.Value }));
    }

    private static void SaveSetting(LibraryDbContext db, string key, string value)
    {
        var setting = db.Settings.Find(key);
        if (setting is null)
            db.Settings.Add(new SettingRecord { Key = key, Value = value });
        else
            setting.Value = value;
    }

    private static void LoadSettings(LibraryDbContext db)
    {
        var settings = db.Settings.AsNoTracking().ToDictionary(s => s.Key, s => s.Value);

        if (int.TryParse(settings.GetValueOrDefault("DayOffset"), CultureInfo.InvariantCulture, out int offset))
            LibraryConfig.DayOffset = offset;

        if (settings.GetValueOrDefault("Culture") is { } cultureName)
        {
            try
            {
                LibraryConfig.Culture = CultureInfo.GetCultureInfo(cultureName);
            }
            catch (CultureNotFoundException)
            {
                // nezinoma kultura - paliekama numatytoji
            }
        }
    }
}
