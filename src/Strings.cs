using System;
using System.Collections.Generic;
using System.Globalization;

namespace DesktopTodo
{
    internal static class Strings
    {
        private static string language = DefaultForCulture(CultureInfo.CurrentUICulture.Name);
        internal static string Language { get { return language; } set { language = Normalize(value); } }
        internal static string DefaultForCulture(string culture) { return culture != null && culture.StartsWith("zh", StringComparison.OrdinalIgnoreCase) ? "zh-CN" : "en"; }
        internal static string Normalize(string value) { return value == "en" ? "en" : "zh-CN"; }
        internal static IEnumerable<string> Keys { get { return text.Keys; } }
        internal static string Get(string key) { return Get(key, language); }
        internal static string Get(string key, string selectedLanguage) { return text[key][Normalize(selectedLanguage) == "en" ? 1 : 0]; }
        internal static string Format(string key, params object[] values) { return String.Format(CultureInfo.InvariantCulture, Get(key), values); }

        private static readonly Dictionary<string, string[]> text = new Dictionary<string, string[]>
        {
            { "AppTitle", new[] { "桌面清单", "TodoListDorothy" } },
            { "AlreadyRunning", new[] { "桌面清单已在运行，可在桌面或右下角托盘找到它。", "TodoListDorothy is already running. Find it on your desktop or in the system tray." } },
            { "OperationFailed", new[] { "操作未完成：{0}", "Could not complete the action: {0}" } },
            { "StartFailed", new[] { "无法启动桌面清单：\n{0}", "Could not start TodoListDorothy:\n{0}" } },
            { "DragHint", new[] { "拖动空白处移动；锁形按钮可锁定位置", "Drag the header to move; use the lock button to lock its position" } },
            { "AddTask", new[] { "添加事项", "Add task" } },
            { "ShowComposer", new[] { "展开添加任务", "Show task input" } },
            { "ToggleLock", new[] { "锁定或解锁位置", "Lock or unlock position" } },
            { "Settings", new[] { "设置", "Settings" } },
            { "InputHint", new[] { "回车添加，Esc 取消", "Enter to add, Esc to cancel" } },
            { "NewTask", new[] { "新任务", "New task" } },
            { "Placeholder", new[] { "输入事项…", "Enter a task…" } },
            { "ConfirmAdd", new[] { "确认添加", "Confirm task" } },
            { "AddTaskName", new[] { "添加任务", "Add task" } },
            { "Pending", new[] { "待完成", "To do" } },
            { "CountOne", new[] { "{0} 项", "{0} task" } },
            { "CountMany", new[] { "{0} 项", "{0} tasks" } },
            { "Completed", new[] { "已完成", "Completed" } },
            { "Opacity", new[] { "背景不透明度", "Background opacity" } },
            { "OpacityValue", new[] { "不透明度数值", "Opacity value" } },
            { "OpacityHint", new[] { "输入 0–100，回车确认", "Enter 0–100 and press Enter" } },
            { "BackgroundColor", new[] { "背景颜色", "Background color" } },
            { "BackgroundValue", new[] { "背景颜色值", "Background hex color" } },
            { "BackgroundHint", new[] { "输入十六进制颜色，例如 #486A82", "Enter a hex color, e.g. #486A82" } },
            { "OpenBackgroundPicker", new[] { "展开色盘", "Open background color picker" } },
            { "IconColor", new[] { "图标颜色", "Icon color" } },
            { "AutoColor", new[] { "自动", "Auto" } },
            { "ResetColorHint", new[] { "恢复随背景自动配色", "Match icon colors to the background" } },
            { "ResetColorName", new[] { "恢复图标自动配色", "Reset automatic icon colors" } },
            { "IconValue", new[] { "图标颜色值", "Icon hex color" } },
            { "IconHint", new[] { "输入十六进制图标颜色", "Enter a hex color for icons" } },
            { "OpenIconPicker", new[] { "展开图标色盘", "Open icon color picker" } },
            { "BackgroundPicker", new[] { "背景色盘", "Background color picker" } },
            { "IconPicker", new[] { "图标色盘", "Icon color picker" } },
            { "ColorPickerHint", new[] { "点击或拖动选色；方向键微调", "Click or drag to select a color; use arrow keys to fine-tune" } },
            { "ColorPickerName", new[] { "饱和度与明度色盘", "Saturation and brightness" } },
            { "HueHint", new[] { "选择色相；左右键微调", "Select a hue; use Left or Right to fine-tune" } },
            { "HueName", new[] { "色相条", "Hue strip" } },
            { "Startup", new[] { "登录 Windows 后自动显示", "Launch at Windows sign-in" } },
            { "OpenData", new[] { "打开数据文件夹", "Open data folder" } },
            { "UndoDelete", new[] { "撤销删除", "Undo delete" } },
            { "ScrollUp", new[] { "向上滚动", "Scroll up" } },
            { "ScrollDown", new[] { "向下滚动", "Scroll down" } },
            { "ScrollThumb", new[] { "滚动滑块", "Scroll thumb" } },
            { "SwitchChinese", new[] { "切换到简体中文", "Switch to Simplified Chinese" } },
            { "SwitchEnglish", new[] { "切换到英语", "Switch to English" } },
            { "LanguageSaved", new[] { "已切换为简体中文", "Language set to English" } },
            { "StartupEnabled", new[] { "已设置开机自动显示", "Launch at sign-in enabled" } },
            { "StartupDisabled", new[] { "已关闭开机自动显示", "Launch at sign-in disabled" } },
            { "StartupFailed", new[] { "启动设置未保存：{0}", "Could not save startup setting: {0}" } },
            { "TrayTitle", new[] { "桌面清单 · 固定在桌面", "TodoListDorothy · Desktop to-do list" } },
            { "Reconnect", new[] { "显示清单 / 重新连接桌面", "Show list / Reconnect to desktop" } },
            { "LockPosition", new[] { "锁定位置", "Lock position" } },
            { "MoveHome", new[] { "移回主屏幕", "Move to primary screen" } },
            { "Exit", new[] { "退出", "Exit" } },
            { "DesktopUnavailable", new[] { "桌面清单暂时无法连接桌面", "Cannot connect to the desktop" } },
            { "UnlockFirst", new[] { "先解锁位置，再移动清单", "Unlock the position before moving" } },
            { "SaveFailed", new[] { "未保存：{0}", "Not saved: {0}" } },
            { "InvalidOpacity", new[] { "请输入 0–100 的不透明度", "Enter an opacity from 0 to 100" } },
            { "InvalidColor", new[] { "请输入六位颜色值，例如 #486A82", "Enter a six-digit hex color, e.g. #486A82" } },
            { "InvalidIconColor", new[] { "请输入六位图标颜色值", "Enter a six-digit hex color for icons" } },
            { "UnlockHint", new[] { "点击解锁位置", "Click to unlock position" } },
            { "LockHint", new[] { "点击锁定位置", "Click to lock position" } },
            { "TaskMenuHint", new[] { "编辑或删除", "Edit or delete" } },
            { "TaskMenuName", new[] { "编辑或删除任务", "Edit or delete task" } },
            { "EditTask", new[] { "编辑任务", "Edit task" } },
            { "DeleteTask", new[] { "删除任务", "Delete task" } },
            { "TaskDeleted", new[] { "已删除 · 可以撤销", "Deleted · Undo is available" } },
            { "EditHint", new[] { "回车保存，Esc 取消", "Enter to save, Esc to cancel" } },
            { "TaskRestored", new[] { "已恢复任务", "Task restored" } },
            { "RecoveryTitle", new[] { "桌面清单 · 数据恢复", "TodoListDorothy · Data recovery" } },
            { "DataRecovered", new[] { "已从上一次备份恢复；损坏文件已留在 Data 文件夹。", "Restored the previous backup. The damaged file was kept in the Data folder." } },
            { "EmptyData", new[] { "数据文件为空。", "The data file is empty." } },
            { "UnreadableData", new[] { "任务文件无法读取，备份也不可用。原文件已保留，请检查 Data 文件夹。", "The task file and its backup cannot be read. Original files were kept; please check the Data folder." } },
            { "UnsupportedData", new[] { "不支持此数据文件版本，请使用对应版本的桌面清单。", "Unsupported data version. Open this file with the matching app version." } },
            { "InvalidTasks", new[] { "任务列表无效。", "The task list is invalid." } },
            { "DamagedTask", new[] { "任务记录损坏或重复。", "A task record is damaged or duplicated." } },
            { "DesktopNotFound", new[] { "暂时未找到 Windows 桌面，请从托盘重试连接桌面。", "Windows desktop was not found. Try reconnecting from the system tray." } },
            { "DesktopAttachFailed", new[] { "无法连接到桌面层。", "Could not attach to the desktop." } },
            { "ShortcutDescription", new[] { "桌面清单 · 便携待办", "TodoListDorothy · Portable to-do list" } }
        };
    }
}
