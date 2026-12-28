namespace Project.Persistence
{
    using Project.Persistence.Constants;
    using SQLite;

    /// <summary>Maps a row from the session_monster_stats relation.</summary>
    [UnityEngine.Scripting.Preserve]
    [Table(DatabaseIdentifiers.TableSessionMonsterStats)]
    public sealed class SessionMonsterStatsRow : RulesetStatisticRow
    {
        /// <summary>Gets or sets the spawn id.</summary>
        [Column(DatabaseIdentifiers.ColumnSpawnId)]
        public string SpawnId { get; set; }

        /// <summary>Gets or sets the confirmed detections.</summary>
        [Column(DatabaseIdentifiers.ColumnConfirmedDetections)]
        public long ConfirmedDetections { get; set; }

        /// <summary>Gets or sets the noises perceived.</summary>
        [Column(DatabaseIdentifiers.ColumnNoisesPerceived)]
        public long NoisesPerceived { get; set; }

        /// <summary>Gets or sets the chases.</summary>
        [Column(DatabaseIdentifiers.ColumnChases)]
        public long Chases { get; set; }

        /// <summary>Gets or sets the attacks.</summary>
        [Column(DatabaseIdentifiers.ColumnAttacks)]
        public long Attacks { get; set; }

        /// <summary>Gets or sets the stuns.</summary>
        [Column(DatabaseIdentifiers.ColumnStuns)]
        public long Stuns { get; set; }
    }
}
