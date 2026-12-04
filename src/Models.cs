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

        public AppState()
        {
            Version = 1; Tasks = new List<TaskItem>(); BackgroundOpacity = 0.82; BackgroundColor = "#161F2C";
            PositionLocked = false; ShowCompleted = true;
        }

        public AppState Clone()
        {
            AppState copy = (AppState)MemberwiseClone();
            copy.Tasks = Tasks.ConvertAll(t => t.Clone());
            return copy;
        }

        public void Validate()
        {
            if (Version != 1) throw new SerializationException("不支持此数据文件版本，请使用对应版本的桌面清单。");
            if (Tasks == null) throw new SerializationException("任务列表无效。");
            HashSet<string> ids = new HashSet<string>();
            foreach (TaskItem task in Tasks)
            {
                if (task == null || String.IsNullOrWhiteSpace(task.Id) || task.Text == null || !ids.Add(task.Id))
                    throw new SerializationException("任务记录损坏或重复。");
            }
            if (Double.IsNaN(BackgroundOpacity) || BackgroundOpacity < 0 || BackgroundOpacity > 1)
                BackgroundOpacity = 0.82;
            RgbColor color;
            BackgroundColor = ColorMath.TryParse(BackgroundColor,out color) ? color.Hex : "#161F2C";
            IconColor = ColorMath.TryParse(IconColor,out color) ? color.Hex : null;
        }
    }
}
