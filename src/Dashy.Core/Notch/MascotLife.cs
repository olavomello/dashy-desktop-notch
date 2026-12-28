namespace Dashy.Core.Notch;

/// <summary>
/// What the mascot does by itself and when it is touched, besides what is going on in the notch.
/// Call it from one thread, and look again after <see cref="NextChange"/>.
/// </summary>
public sealed class MascotLife(TimeProvider time, Random random)
{
    /// <summary>With the second that the splash before it takes.</summary>
    public static readonly TimeSpan ReactionTime = TimeSpan.FromSeconds(4);

    /// <summary>The splash and the whole film.</summary>
    public static readonly TimeSpan WholeFilm = TimeSpan.FromSeconds(5);

    public static readonly TimeSpan BoredAfter = TimeSpan.FromMinutes(5);
    public static readonly TimeSpan BoredFaceTime = TimeSpan.FromSeconds(20);

    /// <summary>It likes to be petted. Only this many visits of the pointer in a row are too much.</summary>
    public const int Pokes = 10;

    /// <summary>Visits farther apart than this are not in a row.</summary>
    public static readonly TimeSpan PokeTime = TimeSpan.FromSeconds(2);

    /// <summary>Only pleased faces. The startled one is for what needs the user.</summary>
    public static IReadOnlyList<MascotMood> Playful { get; } = [MascotMood.Ready, MascotMood.Listening, MascotMood.Sleeping];

    public static IReadOnlyList<MascotMood> Bored { get; } = [MascotMood.Sleeping, MascotMood.Exhausted, MascotMood.Thinking];

    private int _visits;
    private DateTimeOffset _lastVisit;
    private DateTimeOffset _lastAction = time.GetUtcNow();
    private DateTimeOffset _momentEnd;
    private DateTimeOffset _boredFaceEnd;
    private MascotMood _lasting;
    private MascotMood _lastPlayful;
    private MascotMood? _moment;
    private MascotMood? _bored;

    /// <summary>Time until the face may change by itself. Null when only something new changes it.</summary>
    public TimeSpan? NextChange
    {
        get
        {
            DateTimeOffset? next = _moment is not null ? _momentEnd
                : !IsCalm ? null
                : _bored is not null ? _boredFaceEnd
                : _lastAction + BoredAfter;
            var wait = next - time.GetUtcNow();
            return wait < TimeSpan.Zero ? TimeSpan.Zero : wait;
        }
    }

    /// <summary>With nothing else going on. Being tired of many tasks can last for days, so it does not count.</summary>
    private bool IsCalm => _lasting is MascotMood.Neutral or MascotMood.Exhausted;

    /// <summary>The face for now.</summary>
    public MascotMood Look()
    {
        var now = time.GetUtcNow();
        if (_moment is { } moment)
        {
            if (now < _momentEnd)
            {
                return moment;
            }

            _moment = null;
            if (moment == MascotMood.Angry)
            {
                // It holds no grudge.
                React(MascotMood.Ready);
                return MascotMood.Ready;
            }
        }

        if (!IsCalm || now - _lastAction < BoredAfter)
        {
            return _lasting;
        }

        if (_bored is null || now >= _boredFaceEnd)
        {
            _bored = Pick(Bored, _bored);
            _boredFaceEnd = now + BoredFaceTime;
        }

        return _bored.Value;
    }

    /// <summary>Sets the face for as long as things stay as they are.</summary>
    public void Show(MascotMood mood)
    {
        if (mood == _lasting)
        {
            return;
        }

        // What has just ended was an action too.
        Act();
        _lasting = mood;
    }

    /// <summary>Shows a face for a moment, and then goes back.</summary>
    public void React(MascotMood mood) => React(mood, mood == MascotMood.Calendar ? WholeFilm : ReactionTime);

    /// <summary>It comes into view. Even when it is bored, it starts with its usual face.</summary>
    public void Appear()
    {
        var now = time.GetUtcNow();
        if (now - _lastAction >= BoredAfter)
        {
            (_bored, _boredFaceEnd) = (_lasting, now + ReactionTime);
        }
    }

    /// <summary>The user did something, so there is no reason to be bored.</summary>
    public void Act() => (_lastAction, _bored) = (time.GetUtcNow(), null);

    /// <summary>The pointer came to the mascot. It plays along, until it is too much.</summary>
    public void Touch()
    {
        var now = time.GetUtcNow();
        if (Look() == MascotMood.Angry)
        {
            return;
        }

        _visits = now - _lastVisit <= PokeTime ? _visits + 1 : 1;
        _lastVisit = now;
        if (_visits >= Pokes)
        {
            _visits = 0;
            React(MascotMood.Angry, WholeFilm);
        }
        else if (_moment is null)
        {
            _lastPlayful = Pick(Playful, _lastPlayful);
            React(_lastPlayful);
        }
    }

    private void React(MascotMood mood, TimeSpan duration)
    {
        Act();
        (_moment, _momentEnd) = (mood, time.GetUtcNow() + duration);
    }

    /// <summary>Never the same one twice in a row.</summary>
    private MascotMood Pick(IReadOnlyList<MascotMood> moods, MascotMood? last)
    {
        var others = moods.Where(m => m != last).ToList();
        return others[random.Next(others.Count)];
    }
}
