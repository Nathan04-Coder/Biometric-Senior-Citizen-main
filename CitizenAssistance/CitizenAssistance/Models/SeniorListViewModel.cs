using System.Collections.Generic;

namespace CitizenAssistance.Models
{
    public class SeniorListViewModel
    {
        public List<Senior> Seniors { get; set; }
        public int TotalCount { get; set; }

        public SeniorListViewModel()
        {
            Seniors = new List<Senior>();
        }
    }
}
