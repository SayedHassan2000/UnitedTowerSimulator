using System;
using System.Collections.Generic;
using System.Text;

namespace Domain.Entities
{
    public class Airport
    {
        public int Id { get; set; }
        public string IcaoCode { get; set; }
        public string Name { get; set; }
        public Country Country { get; set; }
        public int CountryId { get; set; }
        public ICollection<Scenario> Scenarios { get; set; }

    }
}
