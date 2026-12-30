namespace Cricket.Core.Data
{
    public enum DeliveryType
    {
        Outswing,
        Inswing,
        Bouncer,
        Yorker,
        SlowerBall,
        OffCutter,
        OffBreak,
        LegBreak,
        Googly,
        Doosra,
    }

    public enum BowlingStyle
    {
        Pace,
        OffSpin,
        LegSpin,
    }

    public enum ShotType
    {
        StraightDrive,
        CoverDrive,
        OnDrive,
        Cut,
        Pull,
        Hook,
        Sweep,
        ReverseSweep,
        Flick,
        Glance,
        LateCut,
        Defence,
        Leave,
        Slog,
        Scoop,
    }

    public enum Footwork
    {
        FrontFoot,
        BackFoot,
        AdvanceDownPitch,
    }

    public enum PitchType
    {
        Green,
        Dry,
        Dusty,
        Flat,
        Damp,
    }

    public enum BallLine
    {
        WideOutsideOff,
        OutsideOff,
        Stump,
        OutsideLeg,
        WideOutsideLeg,
    }

    public enum BallLength
    {
        Yorker,
        Full,
        Good,
        Short,
        Bouncer,
    }

    public enum TimingResult
    {
        TooEarly,
        Early,
        Perfect,
        Late,
        TooLate,
    }

    public enum ContactResult
    {
        Leave,
        Missed,
        Bowled,
        Lbw,
        EdgeCaught,
        MisHit,
        Middled,
    }

    public enum BatsHand
    {
        Right,
        Left,
    }

    public enum DismissalType
    {
        None,
        Bowled,
        Lbw,
        Caught,
        RunOut,
        Stumped,
    }
}
