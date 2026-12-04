using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Threading;
using Forms = System.Windows.Forms;

namespace DesktopTodo
{
    internal static class Program
    {
        [STAThread]
        public static int Main(string[] args)
        {
            string data = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Data");
            for (int i=0; i<args.Length; i++)
            {
                if (args[i] == "--data-dir" && i+1 < args.Length) data = args[++i];
            }
            string key;
            using (SHA256 sha = SHA256.Create()) key = BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(Path.GetFullPath(data).ToUpperInvariant()))).Replace("-", "");
            bool created;
            using (Mutex mutex = new Mutex(true, "Local\\DesktopTodo-" + key, out created))
            {
                if (!created) { MessageBox.Show(Strings.Get("AlreadyRunning"), Strings.Get("AppTitle")); return 0; }
                try
                {
                    Application app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
                    app.DispatcherUnhandledException += delegate(object sender, DispatcherUnhandledExceptionEventArgs e)
                    {
                        MessageBox.Show(Strings.Format("OperationFailed", e.Exception.Message), Strings.Get("AppTitle"), MessageBoxButton.OK, MessageBoxImage.Error);
                        e.Handled = true;
                    };
                    app.Run(new TodoWindow(new StateStore(data)));
                    return 0;
                }
                catch (Exception e)
                {
                    MessageBox.Show(Strings.Format("StartFailed", e.Message), Strings.Get("AppTitle"), MessageBoxButton.OK, MessageBoxImage.Error);
                    return 1;
                }
                finally { mutex.ReleaseMutex(); }
            }
        }
    }

    internal sealed class TodoWindow : Window
    {
        private readonly StateStore store;
        private AppState state;
        private Grid view;
        private Border panel;
        private TextBox input;
        private TextBlock status;
        private Forms.NotifyIcon tray;
        private Forms.ToolStripMenuItem trayLock;
        private DispatcherTimer heartbeat, settingsSave;
        private IntPtr hwnd, host;
        private bool moving, ready, shuttingDown;
        private bool syncingAppearance;
        private bool resizeQueued;
        private string selectedColor;
        private string selectedIconColor;
        private bool editingIconColor;
        private double hue, saturation, value;
        private NativeDesktop.Point dragOrigin;
        private NativeDesktop.Rect dragRect;
        private TaskItem deletedTask;
        private int deletedIndex;

        private T Find<T>(string name) where T : class { return view.FindName(name) as T; }
        internal TodoWindow(StateStore dataStore)
        {
            store = dataStore; state = store.Load();
            Strings.Language = state.Language;
            // Check folder writability before presenting editable tasks.
            store.Save(state);
            Title = Strings.Get("AppTitle"); Width = 300; Height = 56; MinHeight = 56; MaxHeight = 680;
            WindowStyle = WindowStyle.None; ResizeMode = ResizeMode.NoResize;
            AllowsTransparency = true; Background = Brushes.Transparent;
            ShowInTaskbar = false; ShowActivated = false; Topmost = false;
            UseLayoutRounding = true; SnapsToDevicePixels = true;
            using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("DesktopTodo.View.xaml"))
                view = (Grid)XamlReader.Load(stream);
            string fontDirectory = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "assets", "fonts") + Path.DirectorySeparatorChar;
            FontFamily = new FontFamily(new Uri(fontDirectory, UriKind.Absolute), "./#Noto Sans SC");
            Content = view; panel = Find<Border>("Panel"); input = Find<TextBox>("NewTask"); status = Find<TextBlock>("StatusText");
            Find<Grid>("DragHeader").SizeChanged+=delegate{ScheduleResize();};
            Find<StackPanel>("TasksPanel").SizeChanged+=delegate{ScheduleResize();};
            Find<StackPanel>("CompletedPanel").SizeChanged+=delegate{ScheduleResize();};
            Find<Border>("SettingsPanel").SizeChanged+=delegate{ScheduleResize();};
            Find<Border>("Composer").IsVisibleChanged+=delegate{ScheduleResize();};
            Find<Border>("SettingsPanel").IsVisibleChanged+=delegate{ScheduleResize();};
            Find<StackPanel>("ColorPickerPanel").IsVisibleChanged+=delegate{ScheduleResize();};
            selectedColor=state.BackgroundColor;
            selectedIconColor=state.IconColor;
            RgbColor initial; ColorMath.TryParse(selectedColor,out initial); ColorMath.ToHsv(initial,out hue,out saturation,out value);
            Find<Button>("AddToggleButton").Click += delegate
            {
                Border composer=Find<Border>("Composer");
                composer.Visibility=composer.Visibility==Visibility.Visible?Visibility.Collapsed:Visibility.Visible;
                if(composer.Visibility==Visibility.Visible) { UpdateLayout(); input.Focus(); }
            };
            Find<Button>("AddButton").Click += delegate { AddTask(); };
            input.KeyDown += delegate(object s, KeyEventArgs e)
            {
                if(e.Key==Key.Enter){AddTask();e.Handled=true;}
                else if(e.Key==Key.Escape){input.Clear();Find<Border>("Composer").Visibility=Visibility.Collapsed;Find<Button>("AddToggleButton").Focus();e.Handled=true;}
            };
            input.TextChanged += delegate { Find<TextBlock>("Placeholder").Visibility = input.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed; };
            Find<Button>("LockButton").Click += delegate { SetLocked(!state.PositionLocked); };
            Find<Button>("SettingsButton").Click += delegate
            {
                Border settings = Find<Border>("SettingsPanel");
                settings.Visibility = settings.Visibility == Visibility.Visible ? Visibility.Collapsed : Visibility.Visible;
                if(settings.Visibility==Visibility.Collapsed) { CommitOpacityInput(); CommitColorInput(); CommitIconColorInput(); SaveAppearance(); }
                SyncStartup();
            };
            Find<Button>("DataButton").Click += delegate { OpenDataFolder(); };
            Find<Button>("CompletedButton").Click += delegate { Change(delegate(AppState s) { s.ShowCompleted = !s.ShowCompleted; }); };
            Find<Button>("UndoButton").Click += delegate { UndoDelete(); };
            Find<Button>("LanguageChineseButton").Click += delegate { SetLanguage("zh-CN"); };
            Find<Button>("LanguageEnglishButton").Click += delegate { SetLanguage("en"); };
            CheckBox startup = Find<CheckBox>("StartupCheck");
            startup.Click += delegate
            {
                try { Startup.SetEnabled(startup.IsChecked == true); SetStatus(Strings.Get(startup.IsChecked == true ? "StartupEnabled" : "StartupDisabled")); }
                catch (Exception e) { SyncStartup(); SetStatus(Strings.Format("StartupFailed", e.Message)); }
            };
            settingsSave = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(350) };
            settingsSave.Tick += delegate { settingsSave.Stop(); SaveAppearance(); };
            Find<Slider>("OpacitySlider").Value = state.BackgroundOpacity * 100;
            Find<Slider>("OpacitySlider").ValueChanged += delegate
            {
                double opacity = Find<Slider>("OpacitySlider").Value / 100;
                ApplyAppearance(opacity,selectedColor);
                QueueAppearanceSave();
            };
            Find<TextBox>("OpacityInput").KeyDown += delegate(object s,KeyEventArgs e) { if(e.Key==Key.Enter){CommitOpacityInput();e.Handled=true;} };
            Find<TextBox>("OpacityInput").LostKeyboardFocus += delegate { CommitOpacityInput(); };
            Find<TextBox>("ColorHexInput").KeyDown += delegate(object s,KeyEventArgs e) { if(e.Key==Key.Enter){CommitColorInput();e.Handled=true;} };
            Find<TextBox>("ColorHexInput").LostKeyboardFocus += delegate { CommitColorInput(); };
            Find<Button>("ColorButton").Click += delegate { OpenColorPicker(false); };
            Find<Button>("IconColorButton").Click += delegate { OpenColorPicker(true); };
            Find<TextBox>("IconColorHexInput").KeyDown += delegate(object s,KeyEventArgs e){if(e.Key==Key.Enter){CommitIconColorInput();e.Handled=true;}};
            Find<TextBox>("IconColorHexInput").LostKeyboardFocus += delegate { CommitIconColorInput(); };
            Find<Button>("ResetIconColorButton").Click += delegate
            {
                selectedIconColor=null;ApplyAppearance(Find<Slider>("OpacitySlider").Value/100,selectedColor);
                ResetPickerHsv();SaveAppearance();
            };
            ConfigurePicker(Find<Grid>("SVPicker"),false);ConfigurePicker(Find<Grid>("HuePicker"),true);
            Grid header = Find<Grid>("DragHeader");
            header.MouseLeftButtonDown += BeginMove; header.MouseMove += ContinueMove;
            header.MouseLeftButtonUp += EndMove;
            header.LostMouseCapture += delegate { if (moving) { moving = false; SavePosition(); } };
            SourceInitialized += delegate { hwnd = new WindowInteropHelper(this).Handle; HwndSource.FromHwnd(hwnd).AddHook(WindowHook); };
            Loaded += delegate
            {
                ready = true; ConnectDesktop();
                if (!String.IsNullOrEmpty(store.RecoveryNotice)) MessageBox.Show(store.RecoveryNotice, Strings.Get("RecoveryTitle"));
            };
            Closing += delegate { shuttingDown = true; settingsSave.Stop(); CommitOpacityInput(); CommitColorInput(); CommitIconColorInput(); SaveAppearance(); if (heartbeat != null) heartbeat.Stop(); if (tray != null) tray.Dispose(); };
            Closed += delegate { Application.Current.Shutdown(); };
            CreateTray(); ApplyAppearance(state.BackgroundOpacity,selectedColor); ApplyLanguage(); SyncStartup();
            heartbeat = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
            heartbeat.Tick += delegate
            {
                if (shuttingDown) return;
                IntPtr current = NativeDesktop.DesktopHost();
                if (current != IntPtr.Zero && (host != current || NativeDesktop.GetParent(hwnd) != current)) ConnectDesktop();
            };
            heartbeat.Start();
        }

        private void CreateTray()
        {
            tray = new Forms.NotifyIcon { Text = Strings.Get("TrayTitle"), Icon = System.Drawing.Icon.ExtractAssociatedIcon(Startup.Executable), Visible = true };
            Forms.ContextMenuStrip menu = new Forms.ContextMenuStrip();
            menu.Items.Add(Strings.Get("Reconnect"), null, delegate { Show(); ConnectDesktop(); }).Tag="Reconnect";
            trayLock = new Forms.ToolStripMenuItem(Strings.Get("LockPosition")) { Tag="LockPosition" }; trayLock.Click += delegate { SetLocked(!state.PositionLocked); }; menu.Items.Add(trayLock);
            menu.Items.Add(Strings.Get("MoveHome"), null, delegate { MoveHome(); }).Tag="MoveHome";
            menu.Items.Add(new Forms.ToolStripSeparator());
            menu.Items.Add(Strings.Get("OpenData"), null, delegate { OpenDataFolder(); }).Tag="OpenData";
            menu.Items.Add(Strings.Get("Exit"), null, delegate { Close(); }).Tag="Exit";
            tray.ContextMenuStrip = menu; tray.DoubleClick += delegate { Show(); ConnectDesktop(); };
        }

        private void SetLanguage(string language)
        {
            language = Strings.Normalize(language);
            if (state.Language == language) return;
            if (!Change(delegate(AppState s) { s.Language=language; }, false)) return;
            ApplyLanguage();
            SetStatus(Strings.Get("LanguageSaved"));
        }

        private void ApplyLanguage()
        {
            Strings.Language = state.Language;
            Language = XmlLanguage.GetLanguage(state.Language);
            Title = Strings.Get("AppTitle");
            foreach (string key in Strings.Keys) view.Resources["L."+key]=Strings.Get(key);
            Button chinese=Find<Button>("LanguageChineseButton"), english=Find<Button>("LanguageEnglishButton");
            chinese.FontWeight=state.Language=="zh-CN"?FontWeights.SemiBold:FontWeights.Normal;
            english.FontWeight=state.Language=="en"?FontWeights.SemiBold:FontWeights.Normal;
            chinese.SetResourceReference(Control.ForegroundProperty,state.Language=="zh-CN"?"IconAccent":"Ink");
            english.SetResourceReference(Control.ForegroundProperty,state.Language=="en"?"IconAccent":"Ink");
            Find<TextBlock>("PickerTargetLabel").Text=Strings.Get(editingIconColor?"IconPicker":"BackgroundPicker");
            tray.Text=Strings.Get("TrayTitle");
            foreach (Forms.ToolStripItem item in tray.ContextMenuStrip.Items)
                if(item.Tag is string)item.Text=Strings.Get((string)item.Tag);
            RenderLockState(); Render();
        }

        private void OpenDataFolder()
        {
            Process.Start(new ProcessStartInfo("explorer.exe", "\"" + store.DirectoryPath + "\"") { UseShellExecute = true });
        }

        private void ScheduleResize()
        {
            if(resizeQueued||shuttingDown)return;resizeQueued=true;
            Dispatcher.BeginInvoke(DispatcherPriority.Loaded,new Action(delegate
            {
                resizeQueued=false;if(shuttingDown)return;
                ResizeToContent();
            }));
        }

        private void ResizeToContent()
        {
            view.Measure(new Size(Width,Double.PositiveInfinity));
            double desired=Math.Max(MinHeight,Math.Min(MaxHeight,view.DesiredSize.Height));
            if(Math.Abs(Height-desired)>.5)Height=desired;
        }

        private IntPtr WindowHook(IntPtr window, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (message==0x0046 && host!=IntPtr.Zero) // WM_WINDOWPOSCHANGING
            {
                NativeDesktop.WindowPosition position=(NativeDesktop.WindowPosition)Marshal.PtrToStructure(lParam,typeof(NativeDesktop.WindowPosition));
                if ((position.Flags&0x0004)==0)
                {
                    position.After=new IntPtr(1); // HWND_BOTTOM: even clicking the widget cannot raise it over apps.
                    Marshal.StructureToPtr(position,lParam,false);
                }
            }
            return IntPtr.Zero;
        }

        private void SyncStartup()
        {
            try { Find<CheckBox>("StartupCheck").IsChecked = Startup.Enabled(); }
            catch { Find<CheckBox>("StartupCheck").IsChecked = false; }
        }

        private void ConnectDesktop()
        {
            try
            {
                host = NativeDesktop.DesktopHost(); NativeDesktop.Attach(hwnd, host);
                NativeDesktop.Rect r; NativeDesktop.GetWindowRect(hwnd, out r);
                int width = r.Right-r.Left, height = r.Bottom-r.Top;
                System.Drawing.Rectangle area = Forms.Screen.PrimaryScreen.WorkingArea;
                int x = state.HasPosition ? state.Left : area.Right-width-38;
                int y = state.HasPosition ? state.Top : area.Top+65;
                MoveClamped(x, y); if (!IsVisible) Show(); SavePosition();
            }
            catch (Exception e)
            {
                Hide();
                tray.BalloonTipTitle = Strings.Get("DesktopUnavailable");
                tray.BalloonTipText = e.Message; tray.ShowBalloonTip(6000);
            }
        }

        private void MoveClamped(int x, int y)
        {
            NativeDesktop.Rect r; NativeDesktop.GetWindowRect(hwnd, out r);
            System.Drawing.Rectangle wanted = new System.Drawing.Rectangle(x, y, Math.Max(1,r.Right-r.Left), Math.Max(1,r.Bottom-r.Top));
            System.Drawing.Rectangle area = Forms.Screen.FromRectangle(wanted).WorkingArea;
            x = Math.Max(area.Left, Math.Min(x, area.Right-wanted.Width));
            y = Math.Max(area.Top, Math.Min(y, area.Bottom-wanted.Height));
            NativeDesktop.Move(hwnd, x, y);
        }

        private void MoveHome()
        {
            if (state.PositionLocked) { SetStatus(Strings.Get("UnlockFirst")); return; }
            NativeDesktop.Rect r; NativeDesktop.GetWindowRect(hwnd, out r);
            System.Drawing.Rectangle area = Forms.Screen.PrimaryScreen.WorkingArea;
            MoveClamped(area.Right-(r.Right-r.Left)-38, area.Top+65); SavePosition();
        }

        private void BeginMove(object sender, MouseButtonEventArgs e)
        {
            DependencyObject element = e.OriginalSource as DependencyObject;
            while (element != null && element != sender)
            {
                if (element is Button) return;
                element = VisualTreeHelper.GetParent(element);
            }
            if (state.PositionLocked) return;
            NativeDesktop.GetCursorPos(out dragOrigin); NativeDesktop.GetWindowRect(hwnd, out dragRect);
            moving = true; ((UIElement)sender).CaptureMouse(); e.Handled = true;
        }

        private void ContinueMove(object sender, MouseEventArgs e)
        {
            if (!moving || state.PositionLocked) return;
            NativeDesktop.Point cursor; NativeDesktop.GetCursorPos(out cursor);
            MoveClamped(dragRect.Left+cursor.X-dragOrigin.X, dragRect.Top+cursor.Y-dragOrigin.Y);
        }

        private void EndMove(object sender, MouseButtonEventArgs e)
        {
            if (!moving) return; moving = false; ((UIElement)sender).ReleaseMouseCapture(); SavePosition();
        }

        private void SavePosition()
        {
            if (hwnd == IntPtr.Zero || host == IntPtr.Zero) return;
            NativeDesktop.Rect r; NativeDesktop.GetWindowRect(hwnd, out r);
            if(state.HasPosition && state.Left==r.Left && state.Top==r.Top)return;
            Change(delegate(AppState s) { s.Left=r.Left; s.Top=r.Top; s.HasPosition=true; }, false);
        }

        private bool Change(Action<AppState> update, bool render = true)
        {
            AppState next = state.Clone(); update(next);
            try { store.Save(next); state = next; if (render) Render(); SetStatus(""); return true; }
            catch (Exception e) { SetStatus(Strings.Format("SaveFailed", e.Message)); return false; }
        }

        private void AddTask()
        {
            if(Find<Border>("Composer").Visibility!=Visibility.Visible)return;
            string text = input.Text.Trim(); if (text.Length == 0) return;
            if (Change(delegate(AppState s) { s.Tasks.Add(new TaskItem { Id=Guid.NewGuid().ToString("N"), Text=text, CreatedUtc=DateTime.UtcNow.ToString("o") }); }))
            { input.Clear(); Find<Border>("Composer").Visibility=Visibility.Collapsed; Find<Button>("AddToggleButton").Focus(); }
        }

        private void SetLocked(bool locked)
        {
            if (moving) { moving=false; Find<Grid>("DragHeader").ReleaseMouseCapture(); SavePosition(); }
            if (Change(delegate(AppState s) { s.PositionLocked=locked; },false)) RenderLockState();
        }

        private void QueueAppearanceSave()
        {
            if(ready && !syncingAppearance && !shuttingDown){settingsSave.Stop();settingsSave.Start();}
        }

        private void SaveAppearance()
        {
            double opacity=Find<Slider>("OpacitySlider").Value/100;
            if(Math.Abs(opacity-state.BackgroundOpacity)<0.00001 && selectedColor==state.BackgroundColor && selectedIconColor==state.IconColor)return;
            if(!Change(delegate(AppState s){s.BackgroundOpacity=opacity;s.BackgroundColor=selectedColor;s.IconColor=selectedIconColor;},false))
            {
                syncingAppearance=true;selectedColor=state.BackgroundColor;selectedIconColor=state.IconColor;Find<Slider>("OpacitySlider").Value=state.BackgroundOpacity*100;
                ApplyAppearance(state.BackgroundOpacity,selectedColor);syncingAppearance=false;
            }
        }

        private void CommitOpacityInput()
        {
            if(syncingAppearance)return;
            double percent;string text=Find<TextBox>("OpacityInput").Text.Trim().TrimEnd('%');
            if(!Double.TryParse(text,NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out percent)||Double.IsNaN(percent)||percent<0||percent>100)
            { Find<TextBox>("OpacityInput").Text=(Find<Slider>("OpacitySlider").Value).ToString("0.#",CultureInfo.InvariantCulture);SetStatus(Strings.Get("InvalidOpacity"));return; }
            Find<Slider>("OpacitySlider").Value=Math.Round(percent,1);SaveAppearance();
        }

        private void CommitColorInput()
        {
            if(syncingAppearance)return;
            RgbColor color;
            if(!ColorMath.TryParse(Find<TextBox>("ColorHexInput").Text,out color))
            { Find<TextBox>("ColorHexInput").Text=selectedColor;SetStatus(Strings.Get("InvalidColor"));return; }
            if(color.Hex!=selectedColor)
            {
                selectedColor=color.Hex;
                ApplyAppearance(Find<Slider>("OpacitySlider").Value/100,selectedColor);ResetPickerHsv();SaveAppearance();
            }
        }

        private string EffectiveIconColor()
        {
            if(selectedIconColor!=null)return selectedIconColor;
            Color color=((SolidColorBrush)view.Resources["Accent"]).Color;
            return new RgbColor(color.R,color.G,color.B).Hex;
        }

        private void CommitIconColorInput()
        {
            if(syncingAppearance)return;RgbColor color;
            if(!ColorMath.TryParse(Find<TextBox>("IconColorHexInput").Text,out color))
            {Find<TextBox>("IconColorHexInput").Text=EffectiveIconColor();SetStatus(Strings.Get("InvalidIconColor"));return;}
            if(color.Hex==EffectiveIconColor())return;
            selectedIconColor=color.Hex;ApplyAppearance(Find<Slider>("OpacitySlider").Value/100,selectedColor);ResetPickerHsv();SaveAppearance();
        }

        private void OpenColorPicker(bool icons)
        {
            StackPanel picker=Find<StackPanel>("ColorPickerPanel");
            if(picker.Visibility==Visibility.Visible && editingIconColor==icons){picker.Visibility=Visibility.Collapsed;return;}
            editingIconColor=icons;
            Find<TextBlock>("PickerTargetLabel").Text=Strings.Get(icons?"IconPicker":"BackgroundPicker");
            picker.Visibility=Visibility.Visible;ResizeToContent();UpdateLayout();ResetPickerHsv();
        }

        private void ResetPickerHsv()
        {
            RgbColor color;ColorMath.TryParse(editingIconColor?EffectiveIconColor():selectedColor,out color);
            ColorMath.ToHsv(color,out hue,out saturation,out value);UpdateColorPicker();
        }

        private void AssignPickerColor()
        {
            string hex=ColorMath.FromHsv(hue,saturation,value).Hex;
            if(editingIconColor)selectedIconColor=hex;else selectedColor=hex;
        }

        private void ApplyAppearance(double opacity,string hex)
        {
            RgbColor color;if(!ColorMath.TryParse(hex,out color))return;
            panel.Background=new SolidColorBrush(Color.FromArgb((byte)Math.Round(255*opacity),color.R,color.G,color.B));
            Find<TextBox>("OpacityInput").Text=(opacity*100).ToString("0.#",CultureInfo.InvariantCulture);
            Find<TextBox>("ColorHexInput").Text=color.Hex;
            Find<Border>("ColorSwatch").Background=new SolidColorBrush(Color.FromRgb(color.R,color.G,color.B));
            bool light=(color.R*0.2126+color.G*0.7152+color.B*0.0722)>165 && opacity>=0.5;
            view.Resources["Ink"]=new SolidColorBrush((Color)ColorConverter.ConvertFromString(light?"#202B36":"#F0F4F8"));
            view.Resources["Muted"]=new SolidColorBrush((Color)ColorConverter.ConvertFromString(light?"#536270":"#A9B6C5"));
            view.Resources["Accent"]=new SolidColorBrush((Color)ColorConverter.ConvertFromString(light?"#236C5C":"#8BE0CA"));
            string iconHex=EffectiveIconColor();
            view.Resources["IconAccent"]=new SolidColorBrush((Color)ColorConverter.ConvertFromString(iconHex));
            view.Resources["IconInk"]=selectedIconColor==null?view.Resources["Muted"]:view.Resources["IconAccent"];
            Find<TextBox>("IconColorHexInput").Text=iconHex;
            Find<Border>("IconColorSwatch").Background=(Brush)view.Resources["IconAccent"];
            view.Resources["Surface"]=new SolidColorBrush(light?Color.FromArgb(14,0,0,0):Color.FromArgb(18,255,255,255));
            panel.BorderBrush=new SolidColorBrush(light?Color.FromArgb(42,0,0,0):Color.FromArgb(46,255,255,255));
        }

        private void ConfigurePicker(Grid picker,bool isHue)
        {
            MouseButtonEventHandler down=delegate(object s,MouseButtonEventArgs e)
            { picker.Focus();picker.CaptureMouse();SelectPickerPoint(picker,e.GetPosition(picker),isHue);e.Handled=true; };
            picker.MouseLeftButtonDown+=down;
            picker.MouseMove+=delegate(object s,MouseEventArgs e){if(picker.IsMouseCaptured && e.LeftButton==MouseButtonState.Pressed)SelectPickerPoint(picker,e.GetPosition(picker),isHue);};
            picker.MouseLeftButtonUp+=delegate(object s,MouseButtonEventArgs e){if(picker.IsMouseCaptured){picker.ReleaseMouseCapture();SaveAppearance();e.Handled=true;}};
            picker.LostMouseCapture+=delegate{SaveAppearance();};
            picker.SizeChanged+=delegate{UpdateColorPicker();};
            picker.KeyDown+=delegate(object s,KeyEventArgs e)
            {
                if(e.Key!=Key.Left && e.Key!=Key.Right && e.Key!=Key.Up && e.Key!=Key.Down)return;
                if(isHue)hue=(hue+(e.Key==Key.Left||e.Key==Key.Down?-2:2)+360)%360;
                else if(e.Key==Key.Left||e.Key==Key.Right)saturation=Math.Max(0,Math.Min(1,saturation+(e.Key==Key.Left?-.01:.01)));
                else value=Math.Max(0,Math.Min(1,value+(e.Key==Key.Down?-.01:.01)));
                AssignPickerColor();
                ApplyAppearance(Find<Slider>("OpacitySlider").Value/100,selectedColor);UpdateColorPicker();SaveAppearance();e.Handled=true;
            };
        }

        private void SelectPickerPoint(Grid picker,Point point,bool isHue)
        {
            if(isHue)hue=Math.Max(0,Math.Min(360,point.X/Math.Max(1,picker.ActualWidth)*360));
            else {saturation=Math.Max(0,Math.Min(1,point.X/Math.Max(1,picker.ActualWidth)));value=1-Math.Max(0,Math.Min(1,point.Y/Math.Max(1,picker.ActualHeight)));}
            AssignPickerColor();
            ApplyAppearance(Find<Slider>("OpacitySlider").Value/100,selectedColor);UpdateColorPicker();QueueAppearanceSave();
        }

        private void UpdateColorPicker()
        {
            RgbColor baseColor=ColorMath.FromHsv(hue,1,1);
            Find<System.Windows.Shapes.Rectangle>("HueBase").Fill=new SolidColorBrush(Color.FromRgb(baseColor.R,baseColor.G,baseColor.B));
            Grid sv=Find<Grid>("SVPicker"),strip=Find<Grid>("HuePicker");
            Canvas.SetLeft(Find<System.Windows.Shapes.Ellipse>("SVMarker"),saturation*sv.ActualWidth-5);
            Canvas.SetTop(Find<System.Windows.Shapes.Ellipse>("SVMarker"),(1-value)*sv.ActualHeight-5);
            Canvas.SetLeft(Find<System.Windows.Shapes.Rectangle>("HueMarker"),hue/360*strip.ActualWidth-2.5);
        }

        private void Render()
        {
            StackPanel active = Find<StackPanel>("TasksPanel"), complete = Find<StackPanel>("CompletedPanel");
            active.Children.Clear(); complete.Children.Clear();
            foreach (TaskItem item in state.Tasks) (item.Done ? complete : active).Children.Add(TaskRow(item));
            int pending = state.Tasks.Count(t => !t.Done), done = state.Tasks.Count-pending;
            Find<TextBlock>("CountText").Text = Strings.Format(pending==1?"CountOne":"CountMany",pending);
            Find<Grid>("TaskHeading").Visibility=pending>0?Visibility.Visible:Visibility.Collapsed;
            Find<ScrollViewer>("TaskScroll").Visibility=state.Tasks.Count>0?Visibility.Visible:Visibility.Collapsed;
            Button completed = Find<Button>("CompletedButton");
            completed.Content = (state.ShowCompleted ? "－" : "＋") + "  " + Strings.Get("Completed") + " · " + done;
            completed.Visibility = done>0 ? Visibility.Visible : Visibility.Collapsed;
            complete.Visibility = state.ShowCompleted ? Visibility.Visible : Visibility.Collapsed;
            Find<Button>("UndoButton").Visibility = deletedTask != null ? Visibility.Visible : Visibility.Collapsed;
            ScheduleResize();
        }

        private void RenderLockState()
        {
            Find<System.Windows.Shapes.Path>("LockIcon").Data = Geometry.Parse(state.PositionLocked ? "M 5,7 L 5,4 C 5,0 12,0 12,4 L 12,7 M 4,7 L 14,7 L 14,15 L 4,15 Z M 9,10 L 9,12" : "M 5,7 L 5,4 C 5,0 12,0 12,4 M 4,7 L 14,7 L 14,15 L 4,15 Z M 9,10 L 9,12");
            Find<System.Windows.Shapes.Path>("LockIcon").SetResourceReference(System.Windows.Shapes.Shape.StrokeProperty,state.PositionLocked?"IconAccent":"IconInk");
            Find<Button>("LockButton").ToolTip = Strings.Get(state.PositionLocked ? "UnlockHint" : "LockHint");
            Find<Grid>("DragHeader").Cursor = state.PositionLocked ? Cursors.Arrow : Cursors.SizeAll;
            if (trayLock != null) trayLock.Checked=state.PositionLocked;
        }

        private FrameworkElement TaskRow(TaskItem item)
        {
            Grid row = new Grid { Margin=new Thickness(0,0,0,5), MinHeight=35 };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width=new GridLength(1,GridUnitType.Star) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width=GridLength.Auto });
            Border bg = new Border { CornerRadius=new CornerRadius(7),Opacity=item.Done?0.45:1 };bg.SetResourceReference(Border.BackgroundProperty,"Surface");
            Grid.SetColumnSpan(bg,2); row.Children.Add(bg);
            TextBlock text = new TextBlock { Text=item.Text, TextWrapping=TextWrapping.Wrap, FontSize=12 };text.SetResourceReference(TextBlock.ForegroundProperty,item.Done?"Muted":"Ink");
            if (item.Done) text.TextDecorations=TextDecorations.Strikethrough;
            CheckBox check = new CheckBox { Content=text, IsChecked=item.Done, Margin=new Thickness(8,7,0,7) };
            System.Windows.Automation.AutomationProperties.SetName(check,item.Text);
            RoutedEventHandler toggle=delegate { Change(delegate(AppState s) { s.Tasks.First(t=>t.Id==item.Id).Done=check.IsChecked==true; }); };
            check.Checked += toggle; check.Unchecked += toggle;
            row.Children.Add(check);
            Canvas dots = new Canvas { Width=12, Height=2, IsHitTestVisible=false, UseLayoutRounding=false, SnapsToDevicePixels=false };
            for(int i=0;i<3;i++)
            {
                System.Windows.Shapes.Ellipse dot = new System.Windows.Shapes.Ellipse { Width=1.6, Height=1.6, UseLayoutRounding=false, SnapsToDevicePixels=false };
                dot.SetResourceReference(System.Windows.Shapes.Shape.FillProperty,"IconInk");
                Canvas.SetLeft(dot,i*5+0.2);Canvas.SetTop(dot,0.2);dots.Children.Add(dot);
            }
            Button more = new Button { Content=dots, Width=43, Padding=new Thickness(5,2,5,2), Margin=new Thickness(1,6,5,6), Background=Brushes.Transparent, ToolTip=Strings.Get("TaskMenuHint") };
            System.Windows.Automation.AutomationProperties.SetName(more,Strings.Get("TaskMenuName"));
            Grid.SetColumn(more,1); row.Children.Add(more);
            ContextMenu menu = new ContextMenu { FontFamily=FontFamily };
            MenuItem edit = new MenuItem { Header=Strings.Get("EditTask") }; edit.Click += delegate { EditTask(item,row,check,more); };
            MenuItem delete = new MenuItem { Header=Strings.Get("DeleteTask") }; delete.Click += delegate
            {
                TaskItem removed=item.Clone(); int index=state.Tasks.FindIndex(t=>t.Id==item.Id);
                if (Change(delegate(AppState s) { s.Tasks.RemoveAll(t=>t.Id==item.Id); }))
                { deletedTask=removed; deletedIndex=index; Find<Button>("UndoButton").Visibility=Visibility.Visible; SetStatus(Strings.Get("TaskDeleted")); }
            };
            menu.Items.Add(edit); menu.Items.Add(delete);
            more.Click += delegate { menu.PlacementTarget=more; menu.IsOpen=true; };
            return row;
        }

        private void EditTask(TaskItem item, Grid row, CheckBox check, Button more)
        {
            check.Visibility=Visibility.Collapsed; more.Visibility=Visibility.Collapsed;
            TextBox editor = new TextBox { Text=item.Text, MaxLength=1000, TextWrapping=TextWrapping.Wrap, Margin=new Thickness(10,8,10,8), ToolTip=Strings.Get("EditHint") };
            Grid.SetColumnSpan(editor,2); row.Children.Add(editor); bool finished=false;
            Action save=delegate
            {
                if (finished) return; finished=true; string text=editor.Text.Trim();
                if (text.Length>0) { if (!Change(delegate(AppState s) { s.Tasks.First(t=>t.Id==item.Id).Text=text; })) finished=false; }
                else Render();
            };
            editor.KeyDown += delegate(object s, KeyEventArgs e) { if(e.Key==Key.Enter) { save(); e.Handled=true; } else if(e.Key==Key.Escape) { finished=true; Render(); e.Handled=true; } };
            editor.LostKeyboardFocus += delegate { save(); };
            editor.Focus(); editor.SelectAll();
        }

        private void UndoDelete()
        {
            if (deletedTask==null) return; TaskItem item=deletedTask;
            if (Change(delegate(AppState s) { s.Tasks.Insert(Math.Min(deletedIndex,s.Tasks.Count),item); }))
            { deletedTask=null; Find<Button>("UndoButton").Visibility=Visibility.Collapsed; SetStatus(Strings.Get("TaskRestored")); }
        }
        private void SetStatus(string text)
        {
            status.Text=text;
            Find<Grid>("Footer").Visibility=String.IsNullOrEmpty(text)&&deletedTask==null?Visibility.Collapsed:Visibility.Visible;
            ScheduleResize();
        }

    }
}
