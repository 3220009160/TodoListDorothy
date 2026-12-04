using System;
using System.IO;
using System.Linq;
using DesktopTodo;

internal static class StorageTests
{
    static void Check(bool passed, string name) { if (!passed) throw new Exception(name); Console.WriteLine("PASS " + name); }
    public static int Main()
    {
        string folder=Path.Combine(Path.GetTempPath(),"DesktopTodo-tests-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        try
        {
            StateStore store=new StateStore(folder); AppState state=store.Load();
            RgbColor parsed;
            Check(ColorMath.TryParse("#abcdef",out parsed)&&parsed.Hex=="#ABCDEF","Hex color parsing and normalization");
            Check(!ColorMath.TryParse("#GGGGGG",out parsed),"Invalid color is rejected");
            Check(ColorMath.FromHsv(0,1,1).Hex=="#FF0000"&&ColorMath.FromHsv(120,1,1).Hex=="#00FF00"&&ColorMath.FromHsv(240,1,1).Hex=="#0000FF","Hue strip spans primary colors");
            Check(ColorMath.FromHsv(175,0,1).Hex=="#FFFFFF"&&ColorMath.FromHsv(175,1,0).Hex=="#000000","Palette reaches white and black");
            double h,s,v;ColorMath.TryParse("#486A82",out parsed);ColorMath.ToHsv(parsed,out h,out s,out v);
            Check(ColorMath.FromHsv(h,s,v).Hex=="#486A82","Palette and numeric color round trip");
            string legacy="{\"Version\":1,\"Tasks\":[],\"BackgroundOpacity\":0.81,\"PositionLocked\":true}";
            File.WriteAllText(store.FilePath,legacy);
            AppState old=store.Load();Check(old.BackgroundColor=="#161F2C"&&old.PositionLocked&&old.BackgroundOpacity==.81,"Existing v1 data keeps settings and receives default color");
            Check(old.IconColor==null,"Legacy data keeps automatic icon colors");
            Check(old.Language=="zh-CN","Existing data without a language retains the Chinese interface");
            System.Globalization.CultureInfo priorCulture=System.Threading.Thread.CurrentThread.CurrentUICulture;
            try
            {
                System.Threading.Thread.CurrentThread.CurrentUICulture=new System.Globalization.CultureInfo("en-AU");
                Check(new AppState().Language=="en","Fresh English-system data starts in English");
                System.Threading.Thread.CurrentThread.CurrentUICulture=new System.Globalization.CultureInfo("zh-TW");
                Check(new AppState().Language=="zh-CN","Fresh Chinese-system data starts in Chinese");
            }
            finally { System.Threading.Thread.CurrentThread.CurrentUICulture=priorCulture; }
            string special="中文任务 / ' \" \\ | $() & \r\n 换行 😀";
            state.Tasks.Add(new TaskItem { Id="one",Text=special,CreatedUtc=DateTime.UtcNow.ToString("o") });
            store.Save(state); AppState loaded=new StateStore(folder).Load();
            Check(loaded.Tasks.Single().Text==special,"Chinese, emoji, quotes, line breaks round trip");
            state.PositionLocked=true; state.HasPosition=true; state.Left=-1420; state.Top=91; state.BackgroundOpacity=0.46; state.Tasks[0].Done=true;
            store.Save(state); loaded=store.Load();
            Check(loaded.Tasks[0].Done && loaded.PositionLocked && loaded.Left==-1420 && Math.Abs(loaded.BackgroundOpacity-.46)<.001,"Completion, lock, multi-monitor position and opacity persist");
            Check(File.Exists(store.FilePath+".bak"),"Atomic replace creates previous-version backup");
            Check(Directory.GetFiles(folder,"*.tmp").Length==0,"No incomplete temp files remain");
            File.WriteAllText(store.FilePath,"{corrupted");
            StateStore recovery=new StateStore(folder); loaded=recovery.Load();
            Check(loaded.Tasks[0].Text==special && !loaded.Tasks[0].Done,"Corrupt primary recovers previous good data");
            Check(Directory.GetFiles(folder,"*.damaged-*").Length==1,"Corrupt original preserved for recovery");
            Check(!String.IsNullOrEmpty(recovery.RecoveryNotice),"Recovery is disclosed");
            string migrated=Path.Combine(folder,"CopiedToAnotherPC"); Directory.CreateDirectory(migrated);
            File.Copy(store.FilePath,Path.Combine(migrated,"tasks.json"));
            Check(new StateStore(migrated).Load().Tasks[0].Text==special,"Folder migration needs no machine paths");
            StateStore appearance=new StateStore(migrated);AppState colored=appearance.Load();colored.BackgroundColor="#EADAC6";colored.BackgroundOpacity=0;
            appearance.Save(colored);AppState restored=appearance.Load();Check(restored.BackgroundColor=="#EADAC6"&&restored.BackgroundOpacity==0,"Custom color and zero-percent opacity survive restart");
            colored.IconColor="#f2a65a";appearance.Save(colored);restored=appearance.Load();
            Check(restored.IconColor=="#F2A65A"&&restored.BackgroundColor=="#EADAC6","Custom icon color is independent and survives restart");
            colored.IconColor=null;appearance.Save(colored);Check(appearance.Load().IconColor==null,"Automatic icon color preference persists");
            colored.IconColor="invalid";appearance.Save(colored);Check(appearance.Load().IconColor==null,"Invalid saved icon color falls back to automatic");
            colored.Language="en";appearance.Save(colored);restored=new StateStore(migrated).Load();
            Check(restored.Language=="en"&&restored.Tasks[0].Text==special&&restored.BackgroundColor=="#EADAC6"&&restored.BackgroundOpacity==0,"English choice persists without changing tasks or appearance");
            colored.Language="zh-CN";appearance.Save(colored);Check(new StateStore(migrated).Load().Language=="zh-CN","Switching back to Chinese persists");
            colored.Language="invalid";appearance.Save(colored);Check(appearance.Load().Language=="zh-CN","Unknown saved language falls back safely");
            File.WriteAllText(store.FilePath,"bad"); File.WriteAllText(store.FilePath+".bak","bad");
            bool rejected=false; try{store.Load();}catch(InvalidDataException){rejected=true;}
            Check(rejected && File.ReadAllText(store.FilePath)=="bad","Both corrupt files fail safely without erasing tasks");
            AppState invalid=new AppState(); invalid.Tasks.Add(new TaskItem{Id="dup",Text="a"}); invalid.Tasks.Add(new TaskItem{Id="dup",Text="b"});
            rejected=false; try{new StateStore(migrated).Save(invalid);}catch(System.Runtime.Serialization.SerializationException){rejected=true;}
            Check(rejected,"Duplicate IDs cannot replace saved data");
            Console.WriteLine("All storage tests passed."); return 0;
        }
        catch(Exception e){Console.Error.WriteLine(e);return 1;}
        finally { if(folder.StartsWith(Path.Combine(Path.GetTempPath(),"DesktopTodo-tests-"),StringComparison.OrdinalIgnoreCase)) Directory.Delete(folder,true); }
    }
}
