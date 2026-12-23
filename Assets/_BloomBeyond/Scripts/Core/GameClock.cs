using System;
using UnityEngine;
using BloomBeyond.Data;
using BloomBeyond.Save;

namespace BloomBeyond.Core
{
    /// <summary>
    /// Counts in-game days. A new day refreshes alien requests, brings care packages to the
    /// mailbox and may start a festival. Plants grow in real time and don't care about days.
    /// </summary>
    public class GameClock : MonoBehaviour
    {
        public int Day { get; private set; } = 1;
        public float Elapsed { get; private set; }

        /// <summary>Fires with the new day number (Godot: a signal).</summary>
        public event Action<int> NewDay;

        private float DayLength => Game.Db != null ? Game.Db.DayLengthSeconds : 480f;
        public float DayProgress => Mathf.Clamp01(Elapsed / DayLength);

        /// <summary>Every 7th day the aliens post bigger weekly requests.</summary>
        public bool IsWeeklyDay => Day % 7 == 0;

        private void Update()
        {
            Elapsed += Time.deltaTime;
            if (Elapsed >= DayLength) AdvanceDay();
        }

        public void AdvanceDay()
        {
            Day++;
            Elapsed = 0f;
            NewDay?.Invoke(Day);
        }

        public bool IsFestival(PlanetData planet) => IsFestivalOn(planet, Day);

        public static bool IsFestivalOn(PlanetData planet, int day) =>
            planet != null && planet.HasFestival && day % planet.FestivalEveryDays == planet.FestivalDayOffset % planet.FestivalEveryDays;

        /// <summary>Days until this planet's next festival (0 = today).</summary>
        public int DaysUntilFestival(PlanetData planet)
        {
            if (planet == null || !planet.HasFestival) return -1;
            for (int i = 0; i <= planet.FestivalEveryDays; i++)
                if (IsFestivalOn(planet, Day + i)) return i;
            return -1;
        }

        public void Capture(SaveData d)
        {
            d.day = Day;
            d.dayTime = Elapsed;
        }

        public void Restore(SaveData d)
        {
            Day = Mathf.Max(1, d.day);
            Elapsed = Mathf.Max(0f, d.dayTime);
        }
    }
}
