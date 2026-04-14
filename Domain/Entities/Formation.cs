using System;
using System.Collections.Generic;
using System.Text;

namespace Domain.Entities
{
    public class Formation
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public double LegSeparation { get; set; }
        public double TaxiSeparation { get; set; }
        public FormationShape Shape { get; set; }
        public ICollection<FormationMember> FormationMembers { get; set; }

    }
}
