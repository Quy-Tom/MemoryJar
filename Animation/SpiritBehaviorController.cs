using System.Windows;
using MemoryJar.Models;
using MemoryJar.Worlds;

namespace MemoryJar.Animation;

/// <summary>Deterministic, frame-rate independent behavior for every registered world spirit.</summary>
public sealed class SpiritBehaviorController
{
    private readonly Random _random;
    private readonly SpiritPersonality _personality;
    private readonly WorldThemeDefinition _theme;
    private double _stateRemaining;
    private double _phase;
    private Point _target;
    private SpiritActivity _activity;

    public SpiritBehaviorController(Guid spiritId, SpiritPersonality personality, WorldThemeDefinition theme)
    {
        _random = new Random(spiritId.GetHashCode());
        _personality = personality;
        _theme = theme;
        _activity = SpiritActivity.Idle;
        var start = theme.Spirit.WalkPoints[0];
        Position = new Point(start.X, start.Y);
        _target = Position;
        _stateRemaining = 2.5;
    }

    public Point Position { get; private set; }
    public SpiritActivity Activity => _activity;
    public bool FacingLeft { get; private set; }
    public int Frame => _activity switch
    {
        SpiritActivity.Blink => 4 + (int)(_phase * 3) % 2,
        SpiritActivity.Sit or SpiritActivity.Rest => 6 + (int)(_phase * 2) % 2,
        SpiritActivity.Sleep => 4 + (int)(_phase * 2) % 2,
        SpiritActivity.Happy => (int)(_phase * 6) % 2,
        SpiritActivity.Celebrate => 2 + (int)(_phase * 6) % 2,
        SpiritActivity.Explore => 6 + (int)(_phase * 6) % 2,
        SpiritActivity.Hop => 2 + (int)(_phase * 5) % 2,
        SpiritActivity.Walk or SpiritActivity.Swim => (int)(_phase * 6) % 4,
        _ => (int)(_phase * 2) % 2
    };

    public void Update(TimeSpan delta, IEnumerable<Memory> memories)
    {
        var seconds = Math.Min(delta.TotalSeconds, .25);
        _phase += seconds;
        _stateRemaining -= seconds;
        if (_stateRemaining <= 0) ChooseNext(memories);

        if (_activity is SpiritActivity.Walk or SpiritActivity.Swim or SpiritActivity.Explore)
        {
            var dx = _target.X - Position.X;
            var dy = _target.Y - Position.Y;
            var distance = Math.Sqrt(dx * dx + dy * dy);
            if (distance < .004) { _stateRemaining = 0; return; }
            var step = Math.Min(distance, seconds * (_activity == SpiritActivity.Explore ? .035 : _theme.Spirit.Aquatic ? .030 : .025));
            var next = new Point(Position.X + dx / distance * step, Position.Y + dy / distance * step);
            if (IsValidWalkSegment(Position, next)) Position = next;
            else { _target = Position; _stateRemaining = 0; }
            FacingLeft = dx < 0;
        }
    }

    public void Trigger(SpiritActivity activity)
    {
        _activity = activity;
        _phase = 0;
        _stateRemaining = activity switch
        {
            SpiritActivity.Celebrate => 2.2,
            SpiritActivity.Happy => 1.4,
            SpiritActivity.Hop => .8,
            _ => 1.2
        };
    }

    private void ChooseNext(IEnumerable<Memory> memories)
    {
        _phase = 0;
        var roll = _random.NextDouble();
        if (_theme.Spirit.Aquatic && roll < .18) { _activity = SpiritActivity.Rest; _stateRemaining = 2.2 + _random.NextDouble() * 2; return; }
        if (_personality == SpiritPersonality.Sleepy && roll < .28) { _activity = SpiritActivity.Sleep; _stateRemaining = 3.5 + _random.NextDouble() * 3; return; }
        if (_personality == SpiritPersonality.Playful && roll < .18) { _activity = SpiritActivity.Hop; _stateRemaining = .8; return; }
        if (roll < .12) { _activity = SpiritActivity.Blink; _stateRemaining = .55; return; }
        if (roll < .24) { _activity = SpiritActivity.Sit; _stateRemaining = 2 + _random.NextDouble() * 2; return; }

        var nearbyMemory = memories.FirstOrDefault(memory => Math.Abs(memory.WorldX - Position.X) < .22 && Math.Abs(memory.WorldY - Position.Y) < .22);
        if ((_personality == SpiritPersonality.Curious || roll < .38) && nearbyMemory is not null)
        {
            var group = CurrentWalkGroup();
            var path = group.Select(index => _theme.Spirit.WalkPoints[index])
                .Select(point => new Point(point.X, point.Y))
                .Where(point => IsValidWalkSegment(Position, point))
                .OrderBy(point => Math.Abs(point.X - nearbyMemory.WorldX) + Math.Abs(point.Y - nearbyMemory.WorldY))
                .FirstOrDefault();
            if (path == default) path = ReachableTarget(group);
            _target = path;
            _activity = SpiritActivity.Explore;
            _stateRemaining = 3.5;
            return;
        }

        var groupForTarget = CurrentWalkGroup();
        var target = ReachableTarget(groupForTarget);
        _target = new Point(target.X, target.Y);
        _activity = _theme.Spirit.Aquatic ? SpiritActivity.Swim : SpiritActivity.Walk;
        _stateRemaining = 2.5 + _random.NextDouble() * 3;
    }

    private IReadOnlyList<int> CurrentWalkGroup()
    {
        if (_theme.Spirit.WalkGroups.Count == 0)
            return Enumerable.Range(0, _theme.Spirit.WalkPoints.Count).ToArray();

        var nearest = Enumerable.Range(0, _theme.Spirit.WalkPoints.Count)
            .OrderBy(index => DistanceSquared(Position, _theme.Spirit.WalkPoints[index]))
            .First();
        return _theme.Spirit.WalkGroups.FirstOrDefault(group => group.Contains(nearest))
            ?? _theme.Spirit.WalkGroups[0];
    }

    private Point ReachableTarget(IReadOnlyList<int> group)
    {
        var candidates = group.Select(index => _theme.Spirit.WalkPoints[index])
            .Select(point => new Point(point.X, point.Y))
            .Where(point => IsValidWalkSegment(Position, point))
            .ToArray();
        return candidates.Length == 0
            ? Position
            : candidates[_random.Next(candidates.Length)];
    }

    private bool IsValidWalkSegment(Point start, Point end)
    {
        if (_theme.Spirit.Aquatic) return true;
        for (var step = 0; step <= 20; step++)
        {
            var t = step / 20d;
            var x = start.X + (end.X - start.X) * t;
            var y = start.Y + (end.Y - start.Y) * t;
            if (x is < .06 or > .94 || y is < .14 or > .93) return false;
            if (_theme.Placement.Exclusions.Any(exclusion => x >= exclusion.X && x <= exclusion.X + exclusion.Width && y >= exclusion.Y && y <= exclusion.Y + exclusion.Height)) return false;
        }
        return true;
    }

    private static double DistanceSquared(Point left, (double X, double Y) right)
    {
        var dx = left.X - right.X;
        var dy = left.Y - right.Y;
        return dx * dx + dy * dy;
    }
}
