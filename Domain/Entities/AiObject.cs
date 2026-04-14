using System;
using System.Collections.Generic;
using System.Text;

namespace Domain.Entities
{
    public class AiObject
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public AiObjectType Type { get; set; }
        public ICollection<ScenarioAiObject> AiObjects { get; set; }
    }
}
