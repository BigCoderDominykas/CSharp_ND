using System.Collections;

namespace Library.Core.Collections;

// Riboto dydzio "paskutiniu" sarasas: naujausias visada pirmas, seniausias isstumiamas.
// Elementai saugomi ziediniame masyve, todel pridejimas neperkelia viso masyvo.
// IEquatable<T> reikalingas, kad pakartotinai pridetas elementas butu perkeltas i prieki, o ne dubliuojamas.
public sealed class RecentList<T> : IEnumerable<T>, ICloneable where T : IEquatable<T>
{
    private readonly T[] _buffer;
    private int _start;     // naujausio elemento vieta masyve
    private int _count;
    private int _version;   // didinamas po kiekvieno pakeitimo, kad enumeratorius pastebetu pokycius

    public RecentList(int capacity)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(capacity, 1);
        _buffer = new T[capacity];
    }

    public int Capacity => _buffer.Length;
    public int Count => _count;

    // 0 - naujausias elementas
    public T this[int index]
    {
        get
        {
            if (index < 0 || index >= _count)
                throw new ArgumentOutOfRangeException(nameof(index), $"Index must be from 0 to {_count - 1}.");
            return _buffer[Position(index)];
        }
    }

    public void Add(T item)
    {
        ArgumentNullException.ThrowIfNull(item);

        int existing = IndexOf(item);
        if (existing >= 0)
            RemoveAt(existing);

        // Naujas elementas dedamas pries dabartini pirma. Jei sarasas pilnas, ta vieta uzima seniausias.
        _start = (_start - 1 + Capacity) % Capacity;
        _buffer[_start] = item;
        if (_count < Capacity)
            _count++;
        _version++;
    }

    public int IndexOf(T item)
    {
        for (int i = 0; i < _count; i++)
            if (_buffer[Position(i)].Equals(item))
                return i;
        return -1;
    }

    public bool Contains(T item) => IndexOf(item) >= 0;

    public void Clear()
    {
        Array.Clear(_buffer);
        _start = _count = 0;
        _version++;
    }

    // Kopija turi savo masyva, todel ja keiciant originalas nepasikeicia. Patys elementai tie patys (nekopijuojami).
    public RecentList<T> Clone()
    {
        var copy = new RecentList<T>(Capacity);
        Array.Copy(_buffer, copy._buffer, Capacity);
        copy._start = _start;
        copy._count = _count;
        return copy;
    }

    object ICloneable.Clone() => Clone();

    public IEnumerator<T> GetEnumerator() => new Enumerator(this);
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    private int Position(int index) => (_start + index) % Capacity;

    private void RemoveAt(int index)
    {
        // Visi velesni elementai pastumiami per viena vieta i prieki
        for (int i = index; i < _count - 1; i++)
            _buffer[Position(i)] = _buffer[Position(i + 1)];
        _buffer[Position(_count - 1)] = default!;
        _count--;
        _version++;
    }

    // Enumeratorius eina nuo naujausio iki seniausio elemento
    private sealed class Enumerator(RecentList<T> list) : IEnumerator<T>
    {
        private readonly int _version = list._version;
        private int _index = -1;
        private T? _current;

        public T Current => _index >= 0 && _index < list._count
            ? _current!
            : throw new InvalidOperationException("Enumeration has not started or has already finished.");

        object IEnumerator.Current => Current;

        public bool MoveNext()
        {
            if (_version != list._version)
                throw new InvalidOperationException("The list was changed while it was being enumerated.");

            if (_index + 1 >= list._count)
            {
                _index = list._count;   // pabaiga, Current nebegalioja
                _current = default;
                return false;
            }

            _index++;
            _current = list[_index];
            return true;
        }

        public void Reset()
        {
            if (_version != list._version)
                throw new InvalidOperationException("The list was changed while it was being enumerated.");
            _index = -1;
            _current = default;
        }

        public void Dispose()
        {
            // nera ka atlaisvinti
        }
    }
}
