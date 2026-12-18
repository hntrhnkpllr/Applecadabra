namespace Applecadabra.Core;

/// <summary>One touch point on a mouse/trackpad surface, normalised 0..1.</summary>
public readonly record struct TouchPoint(double X, double Y, bool Down, int Id);

/// <summary>Button-zone resolution for the mouse surface / trackpad bottom row.</summary>
public static class ButtonZones
{
    /// <summary>Returns 0=primary,1=middle,2=secondary for a normalised x,
    /// honouring button count, split points and left-handed swap.</summary>
    public static int Resolve(double x, DeviceSettings s)
    {
        int zone = s.ButtonCount switch
        {
            <= 1 => 0,
            2 => x < s.PrimarySplit ? 0 : 2,
            _ => x < s.PrimarySplit ? 0 : x < s.MiddleSplit ? 1 : 2,
        };
        if ((s.SwapPrimarySecondary || s.LeftHanded) && zone != 1)
            zone = zone == 0 ? 2 : 0;
        return zone;
    }

    /// <summary>Middle-click trigger test for multi-finger clicks.</summary>
    public static bool IsMiddleClick(IReadOnlyList<TouchPoint> touches, DeviceSettings s)
    {
        if (touches.Count == 0) return false;
        double cx = touches.Average(t => t.X);
        double spread = touches.Max(t => t.X) - touches.Min(t => t.X);
        return s.MiddleClickTrigger switch
        {
            "AnyTwoFinger" => touches.Count == 2,
            "AnyThreeFinger" => touches.Count == 3,
            "WideTwoFinger" => touches.Count == 2 && spread >= s.MinTwoFingerSpread,
            _ => touches.Count == 1 && Resolve(cx, s) == 1, // MiddleZone
        };
    }
}

/// <summary>Smooth (pixel) scrolling: converts finger travel into a decaying
/// velocity so content glides like macOS. Original curve; constants are
/// design choices to tune on hardware (see docs/UNKNOWNS.md).</summary>
public sealed class ScrollSmoother
{
    private double _velX, _velY, _remX, _remY;
    public double FrictionPerSecond { get; set; } = 4.5;
    public double Gain { get; set; } = 1.0;

    public void AddDelta(double dx, double dy, DeviceSettings s)
    {
        if (s.DisableHorizontalScroll) dx = 0;
        if (s.OrthogonalScrollOnly)
        {
            if (Math.Abs(dx) > Math.Abs(dy)) dy = 0; else dx = 0;
        }
        double scale = s.ScrollSpeed * s.ScrollSensitivity * Gain * 1000.0;
        _velX += dx * scale * (s.InverseHorizontalScroll ? -1 : 1);
        _velY += dy * scale * (s.InverseVerticalScroll ? -1 : 1);
        double max = s.MaxScrollDistance * 4000.0;
        _velX = Math.Clamp(_velX, -max, max);
        _velY = Math.Clamp(_velY, -max, max);
    }

    /// <summary>Advance one frame; returns whole pixels to emit this frame.</summary>
    public (int dx, int dy) Tick(double dtSeconds)
    {
        double decay = Math.Exp(-FrictionPerSecond * dtSeconds);
        _remX += _velX * dtSeconds; _remY += _velY * dtSeconds;
        _velX *= decay; _velY *= decay;
        int ix = (int)Math.Truncate(_remX), iy = (int)Math.Truncate(_remY);
        _remX -= ix; _remY -= iy;
        if (Math.Abs(_velX) < 1) _velX = 0;
        if (Math.Abs(_velY) < 1) _velY = 0;
        return (ix, iy);
    }

    public bool IsGliding => _velX != 0 || _velY != 0;
    public void Stop() { _velX = _velY = _remX = _remY = 0; }
}

/// <summary>Tap / swipe classification from touch sequences.</summary>
public static class GestureClassifier
{
    public sealed record Result(GestureTrigger? Trigger, bool IsTap);

    /// <summary>Classify a completed touch sequence. Thresholds are design
    /// choices (reference values unobservable); tune on hardware.</summary>
    public static Result Classify(
        int fingerCount, double travelX, double travelY, double durationMs,
        DeviceSettings s, bool fastSwipe)
    {
        double dist = Math.Sqrt(travelX * travelX + travelY * travelY);
        if (dist < 0.02 && durationMs < 300)
        {
            var tap = fingerCount switch
            {
                1 => s.SwapOneTwoFingerTap ? GestureTrigger.TwoFingerTap : GestureTrigger.OneFingerTap,
                2 => s.SwapOneTwoFingerTap ? GestureTrigger.OneFingerTap : GestureTrigger.TwoFingerTap,
                3 => GestureTrigger.ThreeFingerTap,
                >= 4 => GestureTrigger.FourFingerTap,
                _ => (GestureTrigger?)null
            };
            return new Result(tap, true);
        }
        double threshold = 0.08 / Math.Max(0.1, s.SwipeSensitivity);
        if (dist < threshold) return new Result(null, false);
        bool horizontal = Math.Abs(travelX) >= Math.Abs(travelY);
        double dir = horizontal ? travelX : travelY;
        if (s.SwapSwipeDirection) dir = -dir;
        GestureTrigger t = (horizontal, dir > 0, fastSwipe, fingerCount) switch
        {
            (true, true, true, _) => GestureTrigger.FastSwipeRight,
            (true, false, true, _) => GestureTrigger.FastSwipeLeft,
            (true, true, false, 4) => GestureTrigger.SwipeRight,
            (true, false, false, 4) => GestureTrigger.SwipeLeft,
            (true, true, false, _) => GestureTrigger.SwipeRight,
            (true, false, false, _) => GestureTrigger.SwipeLeft,
            (false, false, _, 4) => GestureTrigger.FourFingerSwipeUp,
            (false, true, _, 4) => GestureTrigger.FourFingerSwipeDown,
            (false, false, true, _) => GestureTrigger.FastSwipeUp,
            (false, true, true, _) => GestureTrigger.FastSwipeDown,
            (false, false, false, _) => GestureTrigger.SwipeUp,
            (false, true, false, _) => GestureTrigger.SwipeDown,
        };
        return new Result(t, false);
    }

    /// <summary>Ignore-area test (trackpad edges / mouse tap shaping).</summary>
    public static bool IsIgnored(TouchPoint p, DeviceSettings s) =>
        s.IgnoreAllTouches
        || p.X < s.IgnoreLeftFraction
        || p.X > 1 - s.IgnoreRightFraction
        || p.Y > 1 - Math.Max(s.IgnoreBottomFraction, s.TapBottomIgnoreFraction);

    /// <summary>Apply 0/90/180/270 rotation to a normalised point.</summary>
    public static TouchPoint Rotate(TouchPoint p, int degrees) => (degrees % 360) switch
    {
        90 => p with { X = p.Y, Y = 1 - p.X },
        180 => p with { X = 1 - p.X, Y = 1 - p.Y },
        270 => p with { X = 1 - p.Y, Y = p.X },
        _ => p
    };
}
