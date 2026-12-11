using System;
using System.Globalization;
using System.IO;
using UnityEngine;
using SharedGazeLabyrinth.Gaze;

namespace SharedGazeLabyrinth.Study
{
    [Serializable]
    public struct PhaseTrialRecord
    {
        public string TimestampUtc;
        public int PhaseIndex;
        public GazeManipulationPhase Condition;
        public bool PartnerPointerManipulated;
        public int MazeSeed;
        public float TaskCompletionTimeSeconds;
        public int ErrorCount;
        public int GlanceCount;
        public float DwellTimeSeconds;
        public bool ManipulationNoticed;
        public int TrustRating;
        public int CompetenceRating;
    }

    public static class StudyLogger
    {
        private static string sessionFilePath;

        public static string GetSessionFilePath()
        {
            if (!string.IsNullOrEmpty(sessionFilePath))
            {
                return sessionFilePath;
            }

            string dir = Path.Combine(Application.persistentDataPath, "StudyLogs");
            Directory.CreateDirectory(dir);
            string fileName = $"labyrinth_study_{DateTime.UtcNow:yyyyMMdd_HHmmss}.csv";
            sessionFilePath = Path.Combine(dir, fileName);

            string header = "TimestampUtc,PhaseIndex,Condition,PartnerPointerManipulated,MazeSeed," +
                            "TaskCompletionTimeSeconds,ErrorCount,GlanceCount,DwellTimeSeconds," +
                            "ManipulationNoticed,TrustRating,CompetenceRating";
            File.WriteAllText(sessionFilePath, header + Environment.NewLine);
            return sessionFilePath;
        }

        public static void AppendRecord(PhaseTrialRecord record)
        {
            string path = GetSessionFilePath();
            string line = string.Join(",",
                record.TimestampUtc,
                record.PhaseIndex.ToString(CultureInfo.InvariantCulture),
                record.Condition.ToString(),
                record.PartnerPointerManipulated ? "1" : "0",
                record.MazeSeed.ToString(CultureInfo.InvariantCulture),
                record.TaskCompletionTimeSeconds.ToString("F3", CultureInfo.InvariantCulture),
                record.ErrorCount.ToString(CultureInfo.InvariantCulture),
                record.GlanceCount.ToString(CultureInfo.InvariantCulture),
                record.DwellTimeSeconds.ToString("F3", CultureInfo.InvariantCulture),
                record.ManipulationNoticed ? "1" : "0",
                record.TrustRating.ToString(CultureInfo.InvariantCulture),
                record.CompetenceRating.ToString(CultureInfo.InvariantCulture));

            File.AppendAllText(path, line + Environment.NewLine);
            Debug.Log($"[StudyLogger] Saved phase {record.PhaseIndex} record to: {path}");
        }
    }
}
