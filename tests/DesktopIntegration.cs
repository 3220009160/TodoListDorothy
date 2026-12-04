using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Automation;
using Forms=System.Windows.Forms;

internal static class DesktopIntegration
{
    delegate bool EnumProc(IntPtr h, IntPtr p);
    [StructLayout(LayoutKind.Sequential)] struct RECT { public int L,T,R,B; }
    [StructLayout(LayoutKind.Sequential)] struct POINT { public int X,Y; }
    [StructLayout(LayoutKind.Sequential)] struct GUIINFO { public int Size; public uint Flags; public IntPtr Active,Focus,Capture,Menu,Move,Caret; public RECT CaretRect; }
    [DllImport("user32.dll")] static extern bool EnumWindows(EnumProc callback,IntPtr p);
    [DllImport("user32.dll")] static extern bool EnumChildWindows(IntPtr parent,EnumProc callback,IntPtr p);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h,out uint p);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h,out RECT r);
    [DllImport("user32.dll")] static extern IntPtr GetParent(IntPtr h);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr h,uint f);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(POINT p);
    [DllImport("user32.dll")] static extern bool GetCursorPos(out POINT p);
    [DllImport("user32.dll")] static extern bool SetCursorPos(int x,int y);
    [DllImport("user32.dll")] static extern void mouse_event(uint flags,uint x,uint y,uint data,UIntPtr extra);
    [DllImport("user32.dll")] static extern bool GetGUIThreadInfo(uint thread,ref GUIINFO info);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern IntPtr SendMessage(IntPtr h,uint msg,IntPtr w,IntPtr l);
    static readonly List<string> checks=new List<string>();
    static void Assert(bool value,string text) { if(!value)throw new Exception(text);checks.Add("PASS "+text); }
    static void Pause() { Forms.Application.DoEvents(); Thread.Sleep(300); }
    static IntPtr Find(int process)
    {
        IntPtr found=IntPtr.Zero;
        EnumProc scan=delegate(IntPtr h,IntPtr p) {uint id;GetWindowThreadProcessId(h,out id);if(id==process && IsWindowVisible(h)){found=h;return false;}return true;};
        EnumWindows(delegate(IntPtr h,IntPtr p){if(!scan(h,p))return false;EnumChildWindows(h,scan,p);return found==IntPtr.Zero;},IntPtr.Zero);return found;
    }
    static AutomationElement Named(AutomationElement root,string name)
    {
        AutomationElement element=root.FindFirst(TreeScope.Descendants,new PropertyCondition(AutomationElement.NameProperty,name));
        if(element==null)throw new Exception("Missing accessible control: "+name);return element;
    }
    static void Invoke(AutomationElement element) {((InvokePattern)element.GetCurrentPattern(InvokePattern.Pattern)).Invoke();Pause();}
    static IntPtr WaitForDesktopWindow(Process process)
    {
        IntPtr widget=IntPtr.Zero;
        for(int i=0;i<40;i++)
        {
            Thread.Sleep(150);widget=Find(process.Id);
            if(widget!=IntPtr.Zero&&GetParent(widget)!=IntPtr.Zero){Pause();return widget;}
        }
        return widget;
    }
    static AutomationElement ById(AutomationElement root,string id)
    {var found=root.FindFirst(TreeScope.Descendants,new PropertyCondition(AutomationElement.AutomationIdProperty,id));if(found==null)throw new Exception("Missing control ID: "+id);return found;}
    static Bitmap Capture(System.Windows.Rect bounds)
    {
        Bitmap bitmap=new Bitmap((int)Math.Round(bounds.Width),(int)Math.Round(bounds.Height));
        using(Graphics graphics=Graphics.FromImage(bitmap))graphics.CopyFromScreen((int)Math.Round(bounds.X),(int)Math.Round(bounds.Y),0,0,bitmap.Size);
        return bitmap;
    }
    static void CheckLockHover(AutomationElement root,string report,string state)
    {
        AutomationElement button=Named(root,"锁定或解锁位置");System.Windows.Rect bounds=button.Current.BoundingRectangle;
        SetCursorPos((int)bounds.X-35,(int)bounds.Y-35);Pause();
        using(Bitmap normal=Capture(bounds))
        {
            SetCursorPos((int)(bounds.X+bounds.Width/2),(int)(bounds.Y+bounds.Height/2));Pause();
            using(Bitmap hover=Capture(bounds))
            {
                int inset=(int)Math.Ceiling(bounds.Width*5/29);bool same=true;
                for(int y=inset;y<normal.Height-inset;y++)for(int x=inset;x<normal.Width-inset;x++)
                    if(normal.GetPixel(x,y)!=hover.GetPixel(x,y))same=false;
                Assert(same,state+" lock icon stays unchanged when hovered");
                hover.Save(Path.ChangeExtension(report,"."+state+"-hover.png"),ImageFormat.Png);
            }
        }
    }
    static void ClickTaskBox(AutomationElement root,string name)
    {
        System.Windows.Rect bounds=Named(root,name).Current.BoundingRectangle;
        double scale=Named(root,"锁定或解锁位置").Current.BoundingRectangle.Width/29;
        SetCursorPos((int)(bounds.X+8.5*scale),(int)(bounds.Y+bounds.Height/2));
        mouse_event(2,0,0,0,UIntPtr.Zero);mouse_event(4,0,0,0,UIntPtr.Zero);Pause();
    }
    static void DragHeader(IntPtr widget)
    {
        RECT r;GetWindowRect(widget,out r);SetCursorPos(r.L+150,r.T+35);mouse_event(2,0,0,0,UIntPtr.Zero);Pause();
        SetCursorPos(r.L+105,r.T+75);Pause();mouse_event(4,0,0,0,UIntPtr.Zero);Pause();
    }
    static void CheckScrolling(AutomationElement root,IntPtr widget,string report)
    {
        for(int i=0;i<10;i++)
        {
            Invoke(Named(root,"展开添加任务"));
            ((ValuePattern)Named(root,"新任务").GetCurrentPattern(ValuePattern.Pattern)).SetValue(i==2?"检查长任务可以在窄滚动条旁自然换行，文字和操作按钮互不遮挡":"滚动测试事项 "+(i+1));
            Invoke(Named(root,"添加任务"));
        }
        AutomationElement viewer=ById(root,"TaskScroll");ScrollPattern scroll=(ScrollPattern)viewer.GetCurrentPattern(ScrollPattern.Pattern);
        Assert(scroll.Current.VerticallyScrollable,"long list enables scrolling");
        AutomationElement bar=ById(viewer,"PART_VerticalScrollBar");
        double scale=Named(root,"锁定或解锁位置").Current.BoundingRectangle.Width/29;
        checks.Add("INFO scrollbar width="+bar.Current.BoundingRectangle.Width+" scale="+scale);
        Assert(bar.Current.BoundingRectangle.Width<=13*scale,"scrollbar uses narrow layout");
        root.SetFocus();Pause();
        scroll.SetScrollPercent(ScrollPattern.NoScroll,50);Pause();
        Assert(scroll.Current.VerticalScrollPercent>45,"scroll content responds to requested offset");
        scroll.SetScrollPercent(ScrollPattern.NoScroll,0);Pause();
        System.Windows.Rect viewport=viewer.Current.BoundingRectangle;
        SetCursorPos((int)viewport.X+40,(int)viewport.Y+40);Pause();mouse_event(0x0800,0,0,unchecked((uint)-120),UIntPtr.Zero);Pause();
        checks.Add("INFO wheel offset="+scroll.Current.VerticalScrollPercent+" viewport="+viewport+" hit="+GetAncestor(WindowFromPoint(new POINT{X=(int)viewport.X+40,Y=(int)viewport.Y+40}),2)+" widget="+widget);
        Assert(scroll.Current.VerticalScrollPercent>0,"mouse wheel scrolls long list");
        scroll.SetScrollPercent(ScrollPattern.NoScroll,0);Pause();
        System.Windows.Rect arrow=Named(root,"向下滚动").Current.BoundingRectangle;
        SetCursorPos((int)(arrow.X+arrow.Width/2),(int)(arrow.Y+arrow.Height/2));mouse_event(2,0,0,0,UIntPtr.Zero);mouse_event(4,0,0,0,UIntPtr.Zero);Pause();
        Assert(scroll.Current.VerticalScrollPercent>0,"small arrow scrolls list");
        scroll.SetScrollPercent(ScrollPattern.NoScroll,0);Pause();
        System.Windows.Rect thumb=Named(root,"滚动滑块").Current.BoundingRectangle;
        SetCursorPos((int)(thumb.X+thumb.Width/2),(int)(thumb.Y+thumb.Height/2));mouse_event(2,0,0,0,UIntPtr.Zero);Pause();
        SetCursorPos((int)(thumb.X+thumb.Width/2),(int)(thumb.Y+thumb.Height/2+60*scale));Pause();mouse_event(4,0,0,0,UIntPtr.Zero);Pause();
        Assert(scroll.Current.VerticalScrollPercent>15,"rounded thumb can be dragged");
        scroll.SetScrollPercent(ScrollPattern.NoScroll,0);Pause();
        thumb=Named(root,"滚动滑块").Current.BoundingRectangle;
        SetCursorPos((int)(thumb.X+thumb.Width/2),(int)(thumb.Bottom+15*scale));mouse_event(2,0,0,0,UIntPtr.Zero);mouse_event(4,0,0,0,UIntPtr.Zero);Pause();
        Assert(scroll.Current.VerticalScrollPercent>0,"transparent track supports page scrolling");
        Invoke(Named(root,"设置"));
        AutomationElement color=Named(root,"背景颜色值");color.SetFocus();((ValuePattern)color.GetCurrentPattern(ValuePattern.Pattern)).SetValue("#161F2C");Named(root,"不透明度数值").SetFocus();Pause();
        Invoke(Named(root,"设置"));scroll.SetScrollPercent(ScrollPattern.NoScroll,35);Pause();
        RECT rect;GetWindowRect(widget,out rect);
        using(Bitmap preview=Capture(new System.Windows.Rect(rect.L,rect.T,rect.R-rect.L,rect.B-rect.T)))preview.Save(Path.ChangeExtension(report,".scroll-dark.png"),ImageFormat.Png);
        Invoke(Named(root,"设置"));color.SetFocus();((ValuePattern)color.GetCurrentPattern(ValuePattern.Pattern)).SetValue("#EADAC6");Named(root,"不透明度数值").SetFocus();Pause();
        Invoke(Named(root,"设置"));Pause();GetWindowRect(widget,out rect);
        using(Bitmap preview=Capture(new System.Windows.Rect(rect.L,rect.T,rect.R-rect.L,rect.B-rect.T)))preview.Save(Path.ChangeExtension(report,".scroll-light.png"),ImageFormat.Png);
    }
    static string WithoutLanguage(string json)
    { return System.Text.RegularExpressions.Regex.Replace(json,"\"Language\":\"[^\"]*\",?",""); }
    static void CheckLanguage(AutomationElement root,IntPtr widget,int processId,string data,string report)
    {
        Assert(ById(root,"SettingsButton").Current.Name=="设置","legacy tasks retain Chinese before choosing a language");
        string before=File.ReadAllText(Path.Combine(data,"tasks.json"));
        double width=root.Current.BoundingRectangle.Width;
        Invoke(ById(root,"AddToggleButton"));
        string draft="An unfinished draft / 未提交草稿";
        ((ValuePattern)ById(root,"NewTask").GetCurrentPattern(ValuePattern.Pattern)).SetValue(draft);
        Invoke(ById(root,"SettingsButton"));Invoke(ById(root,"LanguageEnglishButton"));
        Assert(ById(root,"SettingsButton").Current.Name=="Settings"&&ById(root,"NewTask").Current.Name=="New task","English updates button and input accessibility names immediately");
        Assert(((ValuePattern)ById(root,"NewTask").GetCurrentPattern(ValuePattern.Pattern)).Current.Value==draft,"language switch preserves an unfinished task draft");
        Assert(WithoutLanguage(before)==WithoutLanguage(File.ReadAllText(Path.Combine(data,"tasks.json"))),"language switch only changes the language preference in saved data");
        Assert(ById(root,"CountText").Current.Name=="3 tasks"&&ById(root,"CompletedButton").Current.Name.Contains("Completed"),"English task counts and completed heading update");
        Assert(ById(root,"DataButton").Current.Name=="Open data folder"&&ById(root,"StartupCheck").Current.Name=="Launch at Windows sign-in","English settings and startup labels update");
        Assert(Math.Abs(root.Current.BoundingRectangle.Width-width)<1,"English keeps the compact window width");
        ((TogglePattern)Named(root,"整理今天的灵感与素材").GetCurrentPattern(TogglePattern.Pattern)).Toggle();Pause();
        ((TogglePattern)Named(root,"给重要的项目留出一小时").GetCurrentPattern(TogglePattern.Pattern)).Toggle();Pause();
        Assert(ById(root,"CountText").Current.Name=="1 task","English singular task count is correct");
        ((TogglePattern)Named(root,"整理今天的灵感与素材").GetCurrentPattern(TogglePattern.Pattern)).Toggle();Pause();
        ((TogglePattern)Named(root,"给重要的项目留出一小时").GetCurrentPattern(TogglePattern.Pattern)).Toggle();Pause();
        Invoke(ById(root,"IconColorButton"));
        Assert(ById(root,"PickerTargetLabel").Current.Name=="Icon color picker","expanded color picker uses English");
        Invoke(ById(root,"LanguageChineseButton"));
        Assert(ById(root,"PickerTargetLabel").Current.Name=="图标色盘"&&ById(root,"CountText").Current.Name=="3 项","switching back updates the open picker and counts");
        Invoke(ById(root,"LanguageEnglishButton"));Invoke(ById(root,"IconColorButton"));
        Invoke(Named(root,"Edit or delete task"));
        AutomationElement menuItem=AutomationElement.RootElement.FindFirst(TreeScope.Descendants,new AndCondition(new PropertyCondition(AutomationElement.ProcessIdProperty,processId),new PropertyCondition(AutomationElement.NameProperty,"Delete task")));
        Assert(menuItem!=null,"task context menu is translated");Invoke(menuItem);
        Assert(ById(root,"UndoButton").Current.Name=="Undo delete"&&ById(root,"StatusText").Current.Name=="Deleted · Undo is available","undo action and status are translated");
        Invoke(ById(root,"LanguageChineseButton"));Invoke(ById(root,"UndoButton"));
        Assert(Named(root,"整理今天的灵感与素材")!=null,"undo survives a language switch");
        Invoke(ById(root,"LanguageEnglishButton"));
        AutomationElement opacity=ById(root,"OpacityInput");opacity.SetFocus();
        ((ValuePattern)opacity.GetCurrentPattern(ValuePattern.Pattern)).SetValue("200");
        ById(root,"LanguageEnglishButton").SetFocus();Pause();
        Assert(ById(root,"StatusText").Current.Name=="Enter an opacity from 0 to 100","validation message follows the selected language");
        Assert(WithoutLanguage(before)==WithoutLanguage(File.ReadAllText(Path.Combine(data,"tasks.json"))),"language interactions preserve original task order, completion and appearance");
        RECT bounds;GetWindowRect(widget,out bounds);
        using(Bitmap preview=Capture(new System.Windows.Rect(bounds.L,bounds.T,bounds.R-bounds.L,bounds.B-bounds.T)))preview.Save(Path.ChangeExtension(report,".english.png"),ImageFormat.Png);
    }

    [STAThread]
    public static int Main(string[] args)
    {
        string exe=args[0],data=args[1],report=args[2];Process app=null;object shell=null;bool toggled=false,minimized=false;POINT original;GetCursorPos(out original);
        try
        {
            string[] sampleTasks={"整理今天的灵感与素材","给重要的项目留出一小时","做完之后，出去走一走","写下今天的第一件事"};
            List<string> records=new List<string>();
            for(int i=0;i<sampleTasks.Length;i++)records.Add("{\"Id\":\"sample-"+i+"\",\"Text\":\""+sampleTasks[i]+"\",\"Done\":"+(i==3?"true":"false")+"}");
            Directory.CreateDirectory(data);File.WriteAllText(Path.Combine(data,"tasks.json"),"{\"Version\":1,\"Tasks\":["+String.Join(",",records)+"],\"BackgroundOpacity\":0.82,\"HasPosition\":true,\"Left\":60,\"Top\":80,\"ShowCompleted\":true}");
            app=Process.Start(new ProcessStartInfo(exe,"--data-dir \""+data+"\""){UseShellExecute=false});
            IntPtr widget=WaitForDesktopWindow(app);
            Assert(widget!=IntPtr.Zero,"native widget visible");
            IntPtr parent=GetParent(widget);Assert(parent!=IntPtr.Zero,"native desktop parent exists");
            shell=Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application"));
            shell.GetType().InvokeMember("ToggleDesktop",BindingFlags.InvokeMethod,null,shell,null);toggled=true;Pause();
            Assert(IsWindowVisible(widget)&&!IsIconic(widget),"Win+D keeps widget visible");
            RECT bounds;GetWindowRect(widget,out bounds);
            POINT testPoint=new POINT{X=(bounds.L+bounds.R)/2,Y=bounds.T+25};
            if(GetAncestor(WindowFromPoint(testPoint),2)!=widget)
            {
                // Win+D can restore applications when the shell was already showing the desktop.
                shell.GetType().InvokeMember("MinimizeAll",BindingFlags.InvokeMethod,null,shell,null);
                minimized=true;toggled=false;Pause();
            }
            Assert(GetAncestor(WindowFromPoint(testPoint),2)==widget,"test widget is exposed before sending mouse input");
            using(Bitmap bitmap=new Bitmap(bounds.R-bounds.L,bounds.B-bounds.T))
            {using(Graphics graphics=Graphics.FromImage(bitmap))graphics.CopyFromScreen(bounds.L,bounds.T,0,0,bitmap.Size);bitmap.Save(Path.ChangeExtension(report,".png"),ImageFormat.Png);}
            AutomationElement root=AutomationElement.FromHandle(widget);
            if(args.Length>3&&args[3]=="--language-only")
            {
                CheckLanguage(root,widget,app.Id,data,report);
                SendMessage(widget,0x0010,IntPtr.Zero,IntPtr.Zero);
                Assert(app.WaitForExit(5000),"language test closes normally");
                app=Process.Start(new ProcessStartInfo(exe,"--data-dir \""+data+"\""){UseShellExecute=false,WindowStyle=ProcessWindowStyle.Hidden});
                widget=WaitForDesktopWindow(app);root=AutomationElement.FromHandle(widget);
                Assert(ById(root,"SettingsButton").Current.Name=="Settings","restart restores the English interface");
                Assert(Named(root,sampleTasks[0])!=null,"restart preserves original Chinese task text");
                Invoke(ById(root,"SettingsButton"));Invoke(ById(root,"LanguageChineseButton"));
                Assert(ById(root,"SettingsButton").Current.Name=="设置","Chinese remains selectable after restart");
                SendMessage(widget,0x0010,IntPtr.Zero,IntPtr.Zero);app.WaitForExit(5000);
                File.WriteAllLines(report,checks,Encoding.UTF8);return 0;
            }
            if(args.Length>3&&args[3]=="--scroll-only")
            {
                CheckScrolling(root,widget,report);SendMessage(widget,0x0010,IntPtr.Zero,IntPtr.Zero);app.WaitForExit(3000);
                File.WriteAllLines(report,checks,Encoding.UTF8);return 0;
            }
            CheckLockHover(root,report,"unlocked");
            Invoke(Named(root,"锁定或解锁位置"));CheckLockHover(root,report,"locked");
            Invoke(Named(root,"锁定或解锁位置"));
            string mouseTask="整理今天的灵感与素材";
            ClickTaskBox(root,mouseTask);
            Assert(((TogglePattern)Named(root,mouseTask).GetCurrentPattern(TogglePattern.Pattern)).Current.ToggleState==ToggleState.On,"clicking empty task box center completes task");
            ClickTaskBox(root,mouseTask);
            Assert(((TogglePattern)Named(root,mouseTask).GetCurrentPattern(TogglePattern.Pattern)).Current.ToggleState==ToggleState.Off,"clicking completed task box center restores task");
            Assert(Named(root,"新任务").Current.IsOffscreen,"composer initially collapsed");
            Invoke(Named(root,"展开添加任务"));
            AutomationElement input=Named(root,"新任务");
            System.Windows.Rect inputBounds=input.Current.BoundingRectangle;
            SetCursorPos((int)inputBounds.X+15,(int)(inputBounds.Y+inputBounds.Height/2));mouse_event(2,0,0,0,UIntPtr.Zero);mouse_event(4,0,0,0,UIntPtr.Zero);Pause();
            uint pid;uint thread=GetWindowThreadProcessId(widget,out pid);GUIINFO focus=new GUIINFO();focus.Size=Marshal.SizeOf(typeof(GUIINFO));GetGUIThreadInfo(thread,ref focus);
            Assert(focus.Focus==widget || GetAncestor(focus.Focus,2)==GetAncestor(widget,2),"desktop text input accepts mouse focus");
            // Directed character messages are confined to our own widget, never to another app.
            string typed="keyboard-test";foreach(char c in typed)SendMessage(widget,0x0102,new IntPtr(c),new IntPtr(1));Pause();
            Assert(((ValuePattern)input.GetCurrentPattern(ValuePattern.Pattern)).Current.Value==typed,"focused text box accepts keyboard characters");
            ((ValuePattern)input.GetCurrentPattern(ValuePattern.Pattern)).SetValue("集成测试 · 中文输入 ' & | ✓");Invoke(Named(root,"添加任务"));
            Assert(File.ReadAllText(Path.Combine(data,"tasks.json"),Encoding.UTF8).Contains("集成测试"),"UI add persists Unicode task");
            Assert(Named(root,"新任务").Current.IsOffscreen,"composer collapses after adding");
            AutomationElement task=Named(root,"集成测试 · 中文输入 ' & | ✓");((TogglePattern)task.GetCurrentPattern(TogglePattern.Pattern)).Toggle();Pause();
            Assert(((TogglePattern)Named(root,"集成测试 · 中文输入 ' & | ✓").GetCurrentPattern(TogglePattern.Pattern)).Current.ToggleState==ToggleState.On,"UI completion works");
            Invoke(Named(root,"设置"));
            AutomationElement opacity=Named(root,"不透明度数值");
            opacity.SetFocus();((ValuePattern)opacity.GetCurrentPattern(ValuePattern.Pattern)).SetValue("37.5");Named(root,"背景颜色值").SetFocus();Pause();
            Assert(Math.Abs(((RangeValuePattern)ById(root,"OpacitySlider").GetCurrentPattern(RangeValuePattern.Pattern)).Current.Value-37.5)<.001,"numeric opacity updates slider");
            Assert(File.ReadAllText(Path.Combine(data,"tasks.json")).Contains("\"BackgroundOpacity\":0.375"),"numeric opacity saves");
            ((RangeValuePattern)ById(root,"OpacitySlider").GetCurrentPattern(RangeValuePattern.Pattern)).SetValue(64);Pause();Pause();
            Assert(((ValuePattern)opacity.GetCurrentPattern(ValuePattern.Pattern)).Current.Value=="64","slider updates numeric input");
            AutomationElement hex=Named(root,"背景颜色值");hex.SetFocus();((ValuePattern)hex.GetCurrentPattern(ValuePattern.Pattern)).SetValue("#EADAC6");opacity.SetFocus();Pause();
            Assert(File.ReadAllText(Path.Combine(data,"tasks.json")).Contains("#EADAC6"),"hex color saves");
            Invoke(Named(root,"展开色盘"));
            AutomationElement palette=root.FindFirst(TreeScope.Descendants,new PropertyCondition(AutomationElement.AutomationIdProperty,"SVPicker"));
            if(palette==null)throw new Exception("Palette missing from automation tree");
            System.Windows.Rect paletteBounds=palette.Current.BoundingRectangle;
            SetCursorPos((int)(paletteBounds.X+paletteBounds.Width*.68),(int)(paletteBounds.Y+paletteBounds.Height*.3));Pause();mouse_event(2,0,0,0,UIntPtr.Zero);mouse_event(4,0,0,0,UIntPtr.Zero);Pause();Pause();
            string picked=((ValuePattern)hex.GetCurrentPattern(ValuePattern.Pattern)).Current.Value;
            POINT paletteCursor;GetCursorPos(out paletteCursor);
            checks.Add("INFO palette="+paletteBounds+" selected="+picked+" cursor="+paletteCursor.X+","+paletteCursor.Y+" hit="+GetAncestor(WindowFromPoint(paletteCursor),2)+" widget="+widget+" screen="+Forms.Screen.PrimaryScreen.WorkingArea);
            Assert(picked!="#EADAC6"&&File.ReadAllText(Path.Combine(data,"tasks.json")).Contains(picked),"palette click changes and saves color");
            AutomationElement iconHex=Named(root,"图标颜色值");iconHex.SetFocus();((ValuePattern)iconHex.GetCurrentPattern(ValuePattern.Pattern)).SetValue("#F2A65A");opacity.SetFocus();Pause();
            Assert(File.ReadAllText(Path.Combine(data,"tasks.json")).Contains("\"IconColor\":\"#F2A65A\""),"icon hex input saves custom color");
            Invoke(Named(root,"展开图标色盘"));
            paletteBounds=ById(root,"SVPicker").Current.BoundingRectangle;
            SetCursorPos((int)(paletteBounds.X+paletteBounds.Width*.42),(int)(paletteBounds.Y+paletteBounds.Height*.2));Pause();mouse_event(2,0,0,0,UIntPtr.Zero);mouse_event(4,0,0,0,UIntPtr.Zero);Pause();Pause();
            string pickedIcon=((ValuePattern)iconHex.GetCurrentPattern(ValuePattern.Pattern)).Current.Value;
            POINT actualCursor;GetCursorPos(out actualCursor);
            checks.Add("INFO icon palette="+paletteBounds+" selected="+pickedIcon+" cursor="+actualCursor.X+","+actualCursor.Y+" hit="+GetAncestor(WindowFromPoint(actualCursor),2)+" widget="+widget);
            Assert(pickedIcon!="#F2A65A"&&File.ReadAllText(Path.Combine(data,"tasks.json")).Contains("\"IconColor\":\""+pickedIcon+"\""),"icon palette click changes and saves icon color");
            Assert(((ValuePattern)hex.GetCurrentPattern(ValuePattern.Pattern)).Current.Value==picked,"icon palette leaves background color unchanged");
            Invoke(Named(root,"恢复图标自动配色"));
            Assert(File.ReadAllText(Path.Combine(data,"tasks.json")).Contains("\"IconColor\":null"),"automatic icon color can be restored");
            iconHex.SetFocus();((ValuePattern)iconHex.GetCurrentPattern(ValuePattern.Pattern)).SetValue(pickedIcon);opacity.SetFocus();Pause();
            Invoke(Named(root,"设置"));
            Invoke(Named(root,"锁定或解锁位置"));
            Assert(File.ReadAllText(Path.Combine(data,"tasks.json")).Contains("\"PositionLocked\":true"),"UI lock persists");
            DragHeader(widget);RECT locked;GetWindowRect(widget,out locked);Assert(locked.L==bounds.L&&locked.T==bounds.T,"locked header cannot be dragged");
            Invoke(Named(root,"锁定或解锁位置"));
            Assert(File.ReadAllText(Path.Combine(data,"tasks.json")).Contains("\"PositionLocked\":false"),"UI unlock persists");
            DragHeader(widget);RECT moved;GetWindowRect(widget,out moved);Assert(moved.L!=bounds.L || moved.T!=bounds.T,"unlocked header can be dragged");bounds=moved;
            using(Forms.Form cover=new Forms.Form())
            {
                cover.Text="DesktopTodo integration check";cover.StartPosition=Forms.FormStartPosition.Manual;cover.Bounds=new Rectangle(bounds.L,bounds.T,bounds.R-bounds.L,bounds.B-bounds.T);cover.TopMost=false;
                cover.Show();cover.BringToFront();cover.Activate();Pause();
                POINT center=new POINT{X=(bounds.L+bounds.R)/2,Y=(bounds.T+bounds.B)/2};
                IntPtr hit=WindowFromPoint(center), hitRoot=GetAncestor(hit,2); RECT coverRect;GetWindowRect(cover.Handle,out coverRect);
                checks.Add("INFO widget="+widget+" parent="+parent+" cover="+cover.Handle+" hit="+hit+" root="+hitRoot+" foreground="+GetForegroundWindow()+" coverRect="+coverRect.L+","+coverRect.T+","+coverRect.R+","+coverRect.B+" widgetRect="+bounds.L+","+bounds.T+","+bounds.R+","+bounds.B);
                Assert(hitRoot==cover.Handle,"ordinary application covers the desktop widget");
                List<IntPtr> windows=new List<IntPtr>();EnumWindows(delegate(IntPtr h,IntPtr p){windows.Add(h);return true;},IntPtr.Zero);
                checks.Add("INFO zorder cover="+windows.IndexOf(cover.Handle)+" widget="+windows.IndexOf(widget)+" root="+GetAncestor(widget,2)+" rootindex="+windows.IndexOf(GetAncestor(widget,2)));
                Assert(windows.IndexOf(cover.Handle)>=0 && windows.IndexOf(widget)>windows.IndexOf(cover.Handle),"widget remains beneath ordinary application in Z order");
                cover.Width=(bounds.R-bounds.L)/2;Pause();
                SetCursorPos(bounds.R-45,bounds.T+120);mouse_event(2,0,0,0,UIntPtr.Zero);mouse_event(4,0,0,0,UIntPtr.Zero);Pause();
                POINT overlapping=new POINT{X=bounds.L+50,Y=bounds.T+(bounds.B-bounds.T)/2};
                Assert(GetAncestor(WindowFromPoint(overlapping),2)==cover.Handle,"clicking exposed widget does not raise it over an application");
                cover.Close();Pause();
            }
            // Close gracefully through WM_CLOSE, then relaunch and verify data and position.
            SendMessage(widget,0x0010,IntPtr.Zero,IntPtr.Zero);app.WaitForExit(3000);
            Assert(app.HasExited,"clean exit succeeds");
            app=Process.Start(new ProcessStartInfo(exe,"--data-dir \""+data+"\""){UseShellExecute=false});widget=WaitForDesktopWindow(app);
            root=AutomationElement.FromHandle(widget);task=Named(root,"集成测试 · 中文输入 ' & | ✓");
            Assert(((TogglePattern)task.GetCurrentPattern(TogglePattern.Pattern)).Current.ToggleState==ToggleState.On,"restart restores completed task");
            Invoke(Named(root,"设置"));
            Assert(((ValuePattern)Named(root,"背景颜色值").GetCurrentPattern(ValuePattern.Pattern)).Current.Value==picked,"restart restores selected color");
            Assert(((ValuePattern)Named(root,"图标颜色值").GetCurrentPattern(ValuePattern.Pattern)).Current.Value==pickedIcon,"restart restores custom icon color");
            Assert(((ValuePattern)Named(root,"不透明度数值").GetCurrentPattern(ValuePattern.Pattern)).Current.Value=="64","restart restores numeric opacity");
            Invoke(Named(root,"设置"));
            RECT restored;GetWindowRect(widget,out restored);Assert(restored.L==bounds.L&&restored.T==bounds.T,"restart restores window position");
            CheckScrolling(root,widget,report);
            SendMessage(widget,0x0010,IntPtr.Zero,IntPtr.Zero);app.WaitForExit(3000);
            File.WriteAllLines(report,checks,Encoding.UTF8);return 0;
        }
        catch(Exception e){checks.Add("FAIL "+e);File.WriteAllLines(report,checks,Encoding.UTF8);return 1;}
        finally
        {
            if(app!=null&&!app.HasExited)app.Kill();
            if(minimized)shell.GetType().InvokeMember("UndoMinimizeAll",BindingFlags.InvokeMethod,null,shell,null);
            if(toggled)shell.GetType().InvokeMember("ToggleDesktop",BindingFlags.InvokeMethod,null,shell,null);
            if(shell!=null)Marshal.FinalReleaseComObject(shell);
            SetCursorPos(original.X,original.Y);
        }
    }
}
