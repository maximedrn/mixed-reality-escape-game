namespace Project.Interactions
{
    /// <summary>Identifies one audible room interaction.</summary>
    public enum WorldCue
    {
        /// <summary>Wooden impact or loose handle.</summary>
        Wood,

        /// <summary>Leather and paper falling against a surface.</summary>
        Book,

        /// <summary>Unbroken glass making contact.</summary>
        Glass,

        /// <summary>Glass breaking on impact.</summary>
        GlassBreak,

        /// <summary>Iron or brass making contact.</summary>
        Metal,

        /// <summary>Leather footwear touching the room floor.</summary>
        Step,

        /// <summary>Fingers acquiring a prop.</summary>
        Grip,

        /// <summary>A moving part finds its detent.</summary>
        Latch,

        /// <summary>Weight depressing a floor hatch.</summary>
        Hatch,

        /// <summary>Liquid being poured.</summary>
        Pour,

        /// <summary>A hinge or drawer opens.</summary>
        Open,

        /// <summary>A mechanism rejects the current attempt.</summary>
        Reject,

        /// <summary>The other footfall recorded on a hard floor.</summary>
        StepAlternate,

        /// <summary>Paper and leather as a library book is picked up.</summary>
        BookLift,

        /// <summary>A book settling into a shelf opening.</summary>
        BookSeat,

        /// <summary>The cabinet accepting the order and releasing the key.</summary>
        BookSolved,

        /// <summary>Books dissolving and the cabinet reforming its trial.</summary>
        BookMagic,

        /// <summary>Size of the room sound table.</summary>
        Count,
    }
}
