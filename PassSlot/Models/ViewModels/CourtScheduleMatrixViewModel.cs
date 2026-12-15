using System;
using System.Collections.Generic;
using System.Linq;
using PassSlot.Models;

namespace PassSlot.Models.ViewModels
{
    public class CourtScheduleMatrixViewModel
    {
        public int SelectedVenueId { get; set; }
        public Venue? SelectedVenue { get; set; }
        public DateTime SelectedDate { get; set; }
        public List<Venue> AvailableVenues { get; set; } = new();
        public List<string> Courts { get; set; } = new();
        public List<int> OperatingHours { get; set; } = new(); // 5 to 21
        public Dictionary<string, SlotCellViewModel> Cells { get; set; } = new(); // Key: "{CourtNumber}_{Hour}"

        // Mobile-First declutter & current-hour helpers
        public bool IsSingleVenueOwner => AvailableVenues.Count == 1;
        public bool IsToday => SelectedDate.Date == DateTime.Today;
        public int CurrentHourNow => DateTime.Now.Hour;
        public int? ActiveHour { get; set; }

        public int DefaultActiveHour
        {
            get
            {
                if (ActiveHour.HasValue && OperatingHours.Contains(ActiveHour.Value))
                    return ActiveHour.Value;

                if (IsToday)
                {
                    int nowHour = DateTime.Now.Hour;
                    var upcoming = OperatingHours.FirstOrDefault(h => h >= nowHour);
                    if (upcoming > 0) return upcoming;
                    return OperatingHours.LastOrDefault(21);
                }

                return OperatingHours.FirstOrDefault(8);
            }
        }

        public SlotCellViewModel GetCell(string court, int hour)
        {
            string key = $"{court}_{hour}";
            if (Cells.TryGetValue(key, out var cell))
            {
                return cell;
            }

            return new SlotCellViewModel
            {
                CourtNumber = court,
                Date = SelectedDate,
                Hour = hour,
                Status = MatrixCellStatus.Empty
            };
        }

        public int CountAvailableCourtsAtHour(int hour)
        {
            return Courts.Count(c => GetCell(c, hour).Status == MatrixCellStatus.Empty);
        }
    }
}
