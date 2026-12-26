// Story Pilot. Unofficial modified version of Save Garage. See LICENSE and NOTICE.
using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Text;
using System.Web.Script.Serialization;
using D = System.Collections.Generic.Dictionary<string,object>;

class StoryPilot : Form {
    readonly Color ink=Color.FromArgb(21,39,55), teal=Color.FromArgb(0,104,99);
    readonly string root=AppDomain.CurrentDomain.BaseDirectory;
    string file="",keys="",tag="";
    bool busy=false, loading=false, prison=false;
    ComboBox slots,missions,dest;
    Button browse,edit,keyButton,folderButton,gameButton;
    Label name,status,notice;
    CheckBox agree;
    class Option {
        public string id,label;
        public override string ToString(){return label;}
    }
    T Put<T>(T c,int x,int y,int w,int h) where T:Control {
        c.SetBounds(x,y,w,h); Controls.Add(c); return c;
    }
    Label TextAt(string text,int x,int y,int w,int h,float size,Color color,bool bold=false) {
        return Put(new Label{Text=text,ForeColor=color,Font=new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular),UseMnemonic=false,AutoEllipsis=true},x,y,w,h);
    }
    Button Btn(string text,int x,int y,int w,int h,Color color) {
        var b=Put(new Button{Text=text,FlatStyle=FlatStyle.Flat,BackColor=color,ForeColor=Color.White,Cursor=Cursors.Hand,Font=new Font("Segoe UI",10,FontStyle.Bold)},x,y,w,h);
        b.FlatAppearance.BorderSize=0;return b;
    }
    ComboBox ListAt(int x,int y,int w){
        return Put(new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Font=new Font("Segoe UI",11),IntegralHeight=false,DropDownHeight=330,MaxDropDownItems=12},x,y,w,34);
    }
    string Id(ComboBox c){return c.SelectedItem==null?"":((Option)c.SelectedItem).id;}
    void Fill(ComboBox c, object items){
        c.Items.Clear();
        foreach(D row in (System.Collections.IEnumerable)items)c.Items.Add(new Option{id=(string)row["id"],label=(string)row["label"]});
    }
    public StoryPilot(){
        Text="Story Pilot  |  Unofficial mission editor"; Font=new Font("Segoe UI",10);
        AutoScaleDimensions=new SizeF(96,96);AutoScaleMode=AutoScaleMode.Dpi;
        ClientSize=new Size(694,674); FormBorderStyle=FormBorderStyle.FixedSingle;
        StartPosition=FormStartPosition.CenterScreen;MaximizeBox=false;
        BackColor=Color.FromArgb(246,248,249);ForeColor=ink;
        Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        TextAt("STORY  PILOT",30,18,340,41,21,ink,true);
        TextAt("LOCAL   /   GTA VI",491,30,174,25,10,teal,true).TextAlign=ContentAlignment.TopRight;
        TextAt("Edit a story save on this computer. The original stays untouched.",32,64,638,30,10,ink);
        TextAt("01    OPEN A SAVE",32,108,390,24,10,teal,true);
        browse=Btn("File",32,139,68,39,ink);
        folderButton=Btn("Folder...",106,139,94,39,teal);
        gameButton=Btn("Larp saves",206,139,110,39,ink);
        keyButton=Btn("Keys…",568,139,94,39,ink);
        name=TextAt("Drop a file or folder here",328,148,230,27,10,ink);
        slots=ListAt(32,191,630);
        status=TextAt("Open a saves folder, a SARC slot, a file named 0, a PC backup ZIP, ASAV or decrypted JSAV.",32,231,630,49,10,ink);
        TextAt("02    CHOOSE A MISSION",32,294,380,25,10,teal,true);
        TextAt("OUTPUT SLOT",481,294,180,25,10,teal,true);
        missions=ListAt(32,326,432);dest=ListAt(481,326,181);
        for(int i=1;i<=14;i++) dest.Items.Add("SARC"+i.ToString("D4"));
        notice=TextAt("",32,375,630,86,10,ink);
        agree=Put(new CheckBox{Text="I have a backup and accept these changes.",AutoSize=false},32,462,626,30);
        edit=Btn("Save edited copy…",32,505,630,48,teal);
        TextAt("Experimental  /  A mission may need a call, travel or a character switch.",32,566,635,28,9,ink);
        TextAt("Unofficial modified version of Save Garage. Not supported by NotHGM.",32,605,638,23,9,ink);
        var link=Put(new LinkLabel{Text="Based on Save Garage by NotHGM (https://github.com/NotHGM/save-garage)",LinkColor=teal,Font=new Font("Segoe UI",9)},32,630,640,25);
        link.LinkClicked+=(a,b)=>Process.Start("https://github.com/NotHGM/save-garage");
        AllowDrop=true;
        DragEnter+=(a,e)=>{if(!busy&&e.Data.GetDataPresent(DataFormats.FileDrop))e.Effect=DragDropEffects.Copy;};
        DragDrop+=async(a,e)=>{if(!busy)await Open(((string[])e.Data.GetData(DataFormats.FileDrop))[0]);};
        folderButton.Click+=async(a,b)=>{
            using(var d=new FolderBrowserDialog{Description="Choose a saves folder, player profile, SARC slot or version folder",ShowNewFolderButton=false}){
                if(Directory.Exists(file))d.SelectedPath=file;
                else if(Directory.Exists(GameFolder()))d.SelectedPath=GameFolder();
                if(d.ShowDialog(this)==DialogResult.OK)await Open(d.SelectedPath);
            }
        };
        gameButton.Click+=async(a,b)=>{
            var path=GameFolder();
            if(Directory.Exists(path))await Open(path);
            else folderButton.PerformClick();
        };
        browse.Click+=async(a,b)=>{using(var d=new OpenFileDialog{Title="Select a save file or backup ZIP",Filter="All save files|*.*"})if(d.ShowDialog()==DialogResult.OK)await Open(d.FileName);};
        keyButton.Click+=async(a,b)=>{using(var d=new OpenFileDialog{Title="Choose your own local key file",Filter="JSON files|*.json"})if(d.ShowDialog()==DialogResult.OK){keys=d.FileName;if(slots.SelectedIndex>=0)await Inspect();else status.Text="Key file selected. Now choose a save or folder."; }};
        slots.SelectedIndexChanged+=async(a,b)=>{if(!loading&&slots.SelectedIndex>=0)await Inspect();};
        missions.SelectedIndexChanged+=(a,b)=>{agree.Checked=false;RefreshForm();};
        dest.SelectedIndexChanged+=(a,b)=>{agree.Checked=false;RefreshForm();};
        agree.CheckedChanged+=(a,b)=>RefreshForm();
        edit.Click+=async(a,b)=>await Export();
        FormClosing+=(a,b)=>{if(busy)b.Cancel=true;};
        RefreshForm();
    }
    void RefreshForm(){
        bool ready=!busy&&tag!="";
        browse.Enabled=folderButton.Enabled=gameButton.Enabled=keyButton.Enabled=!busy;
        slots.Enabled=!busy&&slots.Items.Count>0;
        missions.Enabled=ready;dest.Enabled=ready&&Id(slots)!="JSAV";
        agree.Enabled=ready&&missions.SelectedIndex>=0;
        edit.Enabled=agree.Enabled&&agree.Checked&&(!dest.Enabled||dest.SelectedIndex>=0);
        edit.Text=busy?"Working…":"Save edited copy…";
        bool recovery=prison&&Id(missions)!="int_prolo"&&Id(missions)!="int_chase";
        notice.Text=!ready?"":(recovery?"Prologue recovery uses the Gone Fishing world. Money and inventory stay. Other progress, including the map and unlocks, is replaced.":"Money, inventory, vehicles and side records stay. Skipping can miss rewards and contacts. Rewinding may leave later events active.")+
            (dest.Enabled?" Choose an unused manual slot before importing the ZIP.":" Output is a decrypted JSAV file.");
    }
    D Run(object request){
        var json=new JavaScriptSerializer();
        var psi=new ProcessStartInfo(Path.Combine(root,"runtime","python.exe"),"-B engine/pilot.py"){
            WorkingDirectory=root,UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,RedirectStandardOutput=true,RedirectStandardError=true};
        using(var p=Process.Start(psi)){
            var error=p.StandardError.ReadToEndAsync();
            var output=p.StandardOutput.ReadToEndAsync();
            var bytes=Encoding.UTF8.GetBytes(json.Serialize(request));
            p.StandardInput.BaseStream.Write(bytes,0,bytes.Length);p.StandardInput.Close();
            if(!p.WaitForExit(120000)){p.Kill();throw new Exception("The edit timed out. Check the output folder.");}
            error.Wait();
            if(p.ExitCode!=0)throw new Exception("The local editor could not start. Keep the runtime and engine folders beside the app.");
            var r=json.Deserialize<D>(output.Result);
            if(r.ContainsKey("error"))throw new Exception((string)r["error"]);return r;
        }
    }
    async Task<D> Call(object request,string message){
        busy=true;status.Text=message; RefreshForm();
        try{return await Task.Run(()=>Run(request));}
        catch(Exception ex){status.Text=ex.Message;MessageBox.Show(this,ex.Message,"Story Pilot",MessageBoxButtons.OK,MessageBoxIcon.Warning);return null;}
        finally{busy=false;RefreshForm();}
    }
    static string GameFolder(){
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"CNF-Larp-AMD","data","7952987A","saves");
    }
    async Task Open(string path){
        file=path;tag="";name.Text=Path.GetFileName(file.TrimEnd(Path.DirectorySeparatorChar));agree.Checked=false;
        slots.Items.Clear();missions.Items.Clear();dest.SelectedIndex=-1;
        var r=await Call(new{action="open",path=file,keys=keys},"Reading save list…");if(r==null)return;
        loading=true;Fill(slots,r["slots"]);Fill(missions,r["missions"]);slots.SelectedIndex=0;loading=false;
        if((bool)r["needsKeys"]){status.Text="Choose your local keys.json using Keys… to open this container.";RefreshForm();return;}
        await Inspect();
    }
    async Task Inspect(){
        tag="";agree.Checked=false;missions.SelectedIndex=-1;dest.SelectedIndex=-1;
        var r=await Call(new{action="inspect",path=file,slot=Id(slots),keys=keys},"Checking the selected save…");
        if(r==null)return;tag=(string)r["tag"];prison=(bool)r["prison"];
        status.Text="On offer   /   "+r["offers"];RefreshForm();
    }
    async Task Export(){
        bool js=Id(slots)=="JSAV";
        using(var d=new SaveFileDialog{Title="Save a new copy",Filter=js?"Decrypted JSAV|*.jsav":"PC slot ZIP|*.zip",FileName="Story Pilot - "+(js?"edited":dest.Text),OverwritePrompt=true}){
            if(d.ShowDialog()!=DialogResult.OK)return;
            var r=await Call(new{action="edit",path=file,keys=keys,tag=tag,slot=Id(slots),mission=Id(missions),dest=dest.Text,recovery=prison&&agree.Checked,output=d.FileName},"Planning the mission and verifying your copy…");
            if(r==null)return;
            agree.Checked=false;status.Text="Saved and verified. Load menu   /   "+r["title"];
            MessageBox.Show(this,"Saved a verified copy to\n"+d.FileName+"\n\nSelected mission: "+missions.Text+(js?"":"\nGame menu: "+r["title"]+"\nImport only into a spare slot."),"Story Pilot");
        }
    }
    [STAThread] static void Main(){
        Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
        var form=new StoryPilot();
        var args=Environment.GetCommandLineArgs();
        if(args.Length==2 && args[1]=="--check"){
            var response=form.Run(new{action="check"});
            form.Fill(form.missions,response["missions"]);
            Environment.Exit(form.missions.Items.Count==93 ? 0 : 1);
        }
        Application.Run(form);
    }
}
