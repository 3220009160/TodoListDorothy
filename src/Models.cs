using System;
using System.Collections.Generic;
using System.Runtime.Serialization;

namespace DesktopTodo
{
    [DataContract]
    public sealed class TaskItem
    {
        [DataMember] public string Id { get; set; }
        [DataMember] public string Text { get; set; }
        [DataMember] public bool Done { get; set; }
        [DataMember] public string CreatedUtc { get; set; }
        public TaskItem Clone() { return (TaskItem)MemberwiseClone(); }
    }

    [DataContract]
    public sealed class AppState
    {
        [DataMember] public int Version { get; set; }
        [DataMember] public List<TaskItem> Tasks { get; set; }
        [DataMember] public bool PositionLocked { get; set; }
        [DataMember] public double BackgroundOpacity { get; set; }
        [DataMember] public string BackgroundColor { get; set; }
        [DataMember] public string IconColor { get; set; }
        [DataMember] public bool HasPosition { get; set; }
        [DataMember] public int Left { get; set; }
        [DataMember] public int Top { get; set; }
        [DataMember] public bool ShowCompleted { get; set; }
        [DataMember] public string Language { get; set; }

        public AppState()
        {
            Version = 1; Tasks = new List<TaskItem>(); BackgroundOpacity = 0.82; BackgroundColor = "#161F2C";
            PositionLocked = false; ShowCompleted = true;
            Language = Strings.DefaultForCulture(System.Globalization.CultureInfo.CurrentUICulture.Name);
        }

        public AppState Clone()
        {
            AppState copy = (AppState)MemberwiseClone();
            copy.Tasks = Tasks.ConvertAll(t => t.Clone());
            return copy;
        }

        public void Validate()
        {
            Language = Strings.Normalize(Language);
            if (Version != 1) throw new SerializationException(Strings.Get("UnsupportedData", Language));
            if (Tasks == null) throw new SerializationException(Strings.Get("InvalidTasks", Language));
            HashSet<string> ids = new HashSet<string>();
            foreach (TaskItem task in Tasks)
            {
                if (task == null || String.IsNullOrWhiteSpace(task.Id) || task.Text == null || !ids.Add(task.Id))
                    throw new SerializationException(Strings.Get("DamagedTask", Language));
            }
            if (Double.IsNaN(BackgroundOpacity) || BackgroundOpacity < 0 || BackgroundOpacity > 1)
                BackgroundOpacity = 0.82;
            RgbColor color;
            BackgroundColor = ColorMath.TryParse(BackgroundColor,out color) ? color.Hex : "#161F2C";
            IconColor = ColorMath.TryParse(IconColor,out color) ? color.Hex : null;
        }
    }
}
