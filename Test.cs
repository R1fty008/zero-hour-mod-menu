using System; using System.IO; using System.IO.Compression; using System.Linq;
static class Test {
  static int bad; static void Ok(bool c,string n){ Console.WriteLine((c?"pass ":"FAIL ")+n); if(!c) bad++; }
  static string Fail(Action a){ try{a();return null;}catch(ApplicationException e){return e.Message;} }
  static int Main(string[] a){
    var r=a[0]; if(Directory.Exists(r)) Directory.Delete(r,true);
    Core.GameFolder=Path.Combine(r,"steamapps","common","ZH"); Core.DataFolder=Path.Combine(r,"docs");
    Directory.CreateDirectory(Core.GameFolder); Directory.CreateDirectory(Core.DataFolder);
    var w=Path.Combine(Core.WorkshopFolder,"3435493084"); Directory.CreateDirectory(w);
    var stem="l6qA7K07_° Hidden Generals Unlocker by AGX750 °";
    File.WriteAllText(Path.Combine(w,stem+".map"),"map"); File.WriteAllText(Path.Combine(w,stem+".tga"),"t"); File.WriteAllText(Path.Combine(w,"map.ini"),"i"); File.WriteAllText(Path.Combine(w,"map.str"),"s");
    var mine=Path.Combine(Core.MapsFolder,"My Own Map"); Directory.CreateDirectory(mine); File.WriteAllText(Path.Combine(mine,"My Own Map.map"),"x");
    Ok(Core.SyncWorkshop(true)==1,"workshop map copied");
    var d=Directory.GetDirectories(Core.MapsFolder).Single(x=>x!=mine);
    Ok(File.Exists(Path.Combine(d,Path.GetFileName(d)+".map")),"map sits in folder of same name"); Ok(File.Exists(Path.Combine(d,Path.GetFileName(d)+".tga"))&&File.Exists(Path.Combine(d,"map.ini"))&&File.Exists(Path.Combine(d,"map.str")),"preview, rules and text copied");
    File.WriteAllText(Path.Combine(w,"map.ini"),"updated"); Core.SyncWorkshop(true); Ok(File.ReadAllText(Path.Combine(d,"map.ini"))=="updated","workshop update picked up");
    Core.SyncWorkshop(false); Ok(!Directory.Exists(d)&&Directory.Exists(mine),"copies removed for original version, own maps kept");
    Core.SyncWorkshop(true); Directory.Delete(w,true); Core.SyncWorkshop(true); Ok(!Directory.Exists(d)&&File.Exists(Path.Combine(mine,"My Own Map.map")),"unsubscribed map removed, own maps kept");
    var s=Path.Combine(r,"src","Wrap","Inner"); Directory.CreateDirectory(Path.Combine(s,"Data","Movies")); File.WriteAllText(Path.Combine(s,"a.gib"),"b"); File.WriteAllText(Path.Combine(s,"Data","Movies","m.bik"),"b");
    var z=Path.Combine(r,"Cool Mod 1.2.zip"); ZipFile.CreateFromDirectory(Path.Combine(r,"src"),z);
    Ok(Core.AddMod(z)=="Cool Mod 1.2","zip added"); var m=Core.FindMods().Single(x=>x.Name=="Cool Mod 1.2");
    Ok(File.Exists(Path.Combine(m.Folder,"a.gib"))&&m.HiddenBigFiles==1&&m.Playable,"wrapper folders removed"); Core.Prepare(m); Ok(File.Exists(Path.Combine(m.Folder,"a.big")),"gib switched to big");
    Ok(Core.BuildStart(m.Folder,false).Arguments=="-mod \""+m.Folder+"\""&&Core.BuildStart(m.Folder,false).FileName.EndsWith("generalszh.exe"),"start command"); Ok(Core.BuildStart(null,false).Arguments=="","no mod means no arguments");
    Ok(Fail(()=>Core.AddMod(z))!=null,"duplicate refused"); var e=Path.Combine(r,"empty"); Directory.CreateDirectory(e); File.WriteAllText(Path.Combine(e,"readme.txt"),"");
    Ok(Fail(()=>Core.AddMod(e))!=null,"folder without mod files refused"); Ok(!Directory.GetDirectories(Core.ModsFolder).Any(x=>Path.GetFileName(x).StartsWith(".")),"no temporary folders left");
    Ok(File.Exists(Path.Combine(e,"readme.txt")),"source left alone");
    string n; bool o,nm; Core.Load(out n,out o,out nm); Ok(nm,"new menus on by default"); Core.Save("Cool Mod 1.2",true,false); Core.Load(out n,out o,out nm); Ok(n=="Cool Mod 1.2"&&o&&!nm,"choices remembered");
    Ok(Core.FolderToLoad(m,true)==m.Folder,"tick ignored when new menus are not installed");
    Directory.CreateDirectory(Core.NewMenusFolder); File.WriteAllText(Path.Combine(Core.NewMenusFolder,"FreshMenus.big"),"menus"); File.WriteAllText(Path.Combine(m.Folder,"opt.gib"),"off");
    Ok(Core.FindMods().All(x=>x.Name!="Fresh Menus"),"new menus not listed as a mod"); Ok(Core.FolderToLoad(Core.FindMods()[0],true)==Core.NewMenusFolder&&Core.FolderToLoad(Core.FindMods()[0],false)==null&&Core.FolderToLoad(m,false)==m.Folder,"simple choices");
    for(int i=0;i<2;i++){ var cf=Core.FolderToLoad(m,true); var bl=Directory.GetFiles(cf,"*.big").Select(Path.GetFileName).OrderBy(x=>x,StringComparer.OrdinalIgnoreCase).ToArray(); Ok(bl.Length==2&&bl[1].EndsWith("FreshMenus.big")&&File.Exists(Path.Combine(cf,"Data","Movies","m.bik"))&&!File.Exists(Path.Combine(cf,"opt.gib")),"combined folder right, pass "+(i+1)); }
    Ok(File.ReadAllText(Path.Combine(m.Folder,"a.big"))=="b"&&File.ReadAllText(Path.Combine(Core.NewMenusFolder,"FreshMenus.big"))=="menus"&&Core.FindMods().All(x=>!x.Name.StartsWith(".")),"real mods untouched, combined folder hidden");
    var sc=Path.Combine(Core.GameFolder,"Data","Scripts"); Directory.CreateDirectory(sc); foreach(var f in new[]{"SkirmishScripts.scb","MultiplayerScripts.scb","Scripts.ini","Other.txt"}) File.WriteAllText(Path.Combine(sc,f),f);
    var sm=Path.Combine(Core.ModsFolder,"S"); Directory.CreateDirectory(sm); File.Copy(a[1],Path.Combine(sm,"s.big"));
    Ok(Core.HasOwnScripts(Core.FindMods().Single(x=>x.Name=="S")),"mod with scripts recognised"); Ok(!Core.HasOwnScripts(Core.FindMods().Single(x=>x.Name=="Cool Mod 1.2"))&&!Core.HasOwnScripts(Core.FindMods()[0]),"mods without scripts recognised");
    Core.SetScriptsAside(); Core.SetScriptsAside(); Ok(Directory.GetFiles(sc,"*.scb").Length==0&&Directory.GetFiles(sc).Length==4,"scripts set aside, nothing lost"); Core.PutScriptsBack(); Core.PutScriptsBack();
    Ok(Directory.GetFiles(sc).Length==4&&new[]{"SkirmishScripts.scb","MultiplayerScripts.scb","Scripts.ini","Other.txt"}.All(f=>File.ReadAllText(Path.Combine(sc,f))==f),"scripts put back exactly");
    Console.WriteLine(bad+" failed"); return bad; } }
