using Library.Core.Exceptions;
using Library.Core.Models;

namespace Library.Core.Services;

public class LoanService(Catalog catalog)
{
    private readonly Dictionary<int, Member> _members = new();
    private readonly Dictionary<int, Loan> _activeLoans = new();
    private readonly Dictionary<int, Queue<Member>> _waitlists = new();   // leidinio id -> laukiantys
    private List<Loan>? _overdueCache;

    public event Action<Loan>? LoanOpened;
    public event Action<Loan, Money>? LoanClosed;
    public event Action<Member, LibraryItem>? ItemReservedFor;

    public IReadOnlyCollection<Member> Members => _members.Values;
    public IReadOnlyCollection<Loan> ActiveLoans => _activeLoans.Values;

    public Member? FindMember(int id) => _members.GetValueOrDefault(id);
    public Member GetMember(int id) => FindMember(id) ?? throw new MemberNotFoundException(id);
    public Loan? FindLoan(int itemId) => _activeLoans.GetValueOrDefault(itemId);

    // Visos paskolos: dabartines ir jau grazintos
    public IEnumerable<Loan> AllLoans() => _activeLoans.Values.Concat(_members.Values.SelectMany(m => m.History));

    // Iteratorius: paskolos, kuriu terminas baigiasi per artimiausias dienas
    public IEnumerable<Loan> DueWithin(int days)
    {
        var limit = LibraryConfig.Today.AddDays(days);
        foreach (var loan in _activeLoans.Values.OrderBy(l => l.DueOn))
        {
            if (loan.DueOn > limit)
                yield break;   // toliau eina tik velesni terminai
            if (loan.DaysOverdue() == 0)
                yield return loan;
        }
    }

    // Iteratorius per visas laukimo eiles: (leidinio id, vieta eileje, narys)
    public IEnumerable<(int ItemId, int Position, Member Member)> WaitlistEntries()
    {
        foreach (var (itemId, queue) in _waitlists)
        {
            int position = 1;
            foreach (var member in queue)
                yield return (itemId, position++, member);
        }
    }

    public Member RegisterMember(string name, MembershipTier tier = MembershipTier.Basic, int? maxLoans = null, int age = 18)
    {
        var member = new Member(name, tier, maxLoans, age);
        _members.Add(member.Id, member);
        return member;
    }

    public IEnumerable<Member> WaitingFor(int itemId) => _waitlists.GetValueOrDefault(itemId) ?? Enumerable.Empty<Member>();

    public IReadOnlyList<Loan> Overdue() =>
        _overdueCache ??= _activeLoans.Values.Where(l => l.DaysOverdue() > 0).OrderByDescending(l => l.DaysOverdue()).ToList();

    // Kvieciama pakeitus data, kad veluojancios paskolos butu perskaiciuotos
    public void InvalidateCache() => _overdueCache = null;

    public bool TryCheckout(int memberId, int itemId, out Loan? loan, out string message)
    {
        loan = null;
        if (FindMember(memberId) is not { } member)
        {
            message = $"There is no member with id {memberId}.";
            return false;
        }
        if (!catalog.TryGet(itemId, out var item))
        {
            message = $"There is no item with id {itemId}.";
            return false;
        }

        var queue = _waitlists.GetValueOrDefault(itemId);
        var firstInLine = queue?.Count > 0 ? queue.Peek() : null;

        string? refusal = item switch
        {
            { IsAvailable: false } when _activeLoans[itemId].Member == member => $"{member.Name} already has '{item.Title}'.",
            { IsAvailable: false } => AddToWaitlist(member, item),
            Dvd { AgeRating: var rating } when member.Age < rating => $"'{item.Title}' is rated {rating}+, {member.Name} is only {member.Age}.",
            _ when firstInLine is not null && firstInLine != member => $"'{item.Title}' is reserved for {firstInLine.Name}.",
            _ when member.HasUnpaidFines => $"{member.Name} must return overdue items or pay fines first " +
                                            $"(owes {member.OutstandingFines}, overdue items {member.PendingFines}).",
            _ when !member.CanBorrow => $"{member.Name} has reached the limit of {member.MaxLoans} loans.",
            _ => null,
        };
        if (refusal is not null)
        {
            message = refusal;
            return false;
        }

        if (firstInLine == member)
            queue!.Dequeue();

        loan = new Loan(item, member, LibraryConfig.Today);
        item.MarkBorrowed();
        member.ActiveLoans.Add(loan);
        _activeLoans[itemId] = loan;
        _overdueCache = null;
        LoanOpened?.Invoke(loan);
        message = $"{member.Name} borrowed '{item.Title}', due {loan.DueOn:yyyy-MM-dd}.";
        return true;
    }

    public bool TryReturn(int itemId, out Money fine, out string message)
    {
        fine = Money.Zero;
        if (!_activeLoans.Remove(itemId, out var loan))
        {
            message = $"Item {itemId} is not on loan.";
            return false;
        }

        fine = loan.CalculateFine();
        loan.ReturnedOn = LibraryConfig.Today;
        loan.Item.MarkReturned();
        loan.Member.ActiveLoans.Remove(loan);
        loan.Member.History.Add(loan);
        loan.Member.AddFine(fine);
        _overdueCache = null;
        LoanClosed?.Invoke(loan, fine);

        // Pranesama pirmam eileje, kad leidinys jo laukia
        if (_waitlists.GetValueOrDefault(itemId)?.FirstOrDefault() is { } next)
            ItemReservedFor?.Invoke(next, loan.Item);

        message = fine > Money.Zero
            ? $"'{loan.Item.Title}' returned {loan.DaysOverdue()} day(s) late. Fine: {fine}."
            : $"'{loan.Item.Title}' returned on time.";
        return true;
    }

    private string AddToWaitlist(Member member, LibraryItem item)
    {
        var queue = _waitlists.GetValueOrDefault(item.Id);
        queue ??= _waitlists[item.Id] = new Queue<Member>();
        if (queue.Contains(member))
            return $"{member.Name} is already waiting for '{item.Title}'.";

        queue.Enqueue(member);
        return $"'{item.Title}' is on loan. {member.Name} is number {queue.Count} on the waiting list.";
    }

    // Toliau - metodai duomenu atkurimui is duomenu bazes. Jie nekelia ivykiu ir netikrina taisykliu.
    internal void RestoreMember(Member member) => _members.Add(member.Id, member);

    internal void RestoreLoan(Loan loan)
    {
        if (loan.ReturnedOn is null)
        {
            loan.Item.RestoreAsBorrowed();
            loan.Member.ActiveLoans.Add(loan);
            _activeLoans[loan.Item.Id] = loan;
        }
        else
        {
            loan.Member.History.Add(loan);
        }
        _overdueCache = null;
    }

    internal void RestoreWaitlistEntry(int itemId, Member member)
    {
        var queue = _waitlists.GetValueOrDefault(itemId);
        queue ??= _waitlists[itemId] = new Queue<Member>();
        queue.Enqueue(member);
    }
}
