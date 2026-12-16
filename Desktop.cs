// MIRT Desktop 1.1 • MIT. Entry point for the combined Windows package.
using System;
using System.IO;
using System.Drawing;
using System.Diagnostics;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

sealed class Desk:Form {
 readonly Color bg=Color.FromArgb(13,14,19),panel=Color.FromArgb(23,24,32),txt=Color.FromArgb(244,244,250),muted=Color.FromArgb(179,182,200),ice=Color.FromArgb(176,226,246),pink=Color.FromArgb(247,204,227);
 RichTextBox talk;
 TextBox input;
 Label state;
 Button send,save;
 string endpoint="http://127.0.0.1:11434/v1/chat/completions",model="",key="",lastReply="";
 bool busy=false;
 Label Caption(Control c,string text,int x,int y,int width,int height,float size,Color color,bool bold=false){
    var l=new Label{Location=new Point(x,y),Size=new Size(width,height),ForeColor=color,Font=new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular),AutoEllipsis=true,Text=text,TextAlign=ContentAlignment.MiddleLeft,UseMnemonic=false};
    c.Controls.Add(l);return l;
 }
 Button Btn(Control c,string caption,int x,int y,int width,Action click,bool primary=false){
    var b=new Button{Location=new Point(x,y),Size=new Size(width,40),Text=caption,BackColor=primary?pink:Color.FromArgb(38,40,53),ForeColor=primary?bg:txt,FlatStyle=FlatStyle.Flat,UseVisualStyleBackColor=false,Cursor=Cursors.Hand,Font=new Font("Segoe UI",10,FontStyle.Bold)};
    b.FlatAppearance.BorderSize=0;b.FlatAppearance.MouseOverBackColor=primary?ice:Color.FromArgb(58,58,73);b.Click+=(s,e)=>click();c.Controls.Add(b);return b;
 }
 TextBox Field(Control c,string text,int x,int y,int w,bool secret=false){
    var box=new TextBox{Location=new Point(x,y),Width=w,Text=text,Font=new Font("Segoe UI",11),BackColor=panel,ForeColor=txt,BorderStyle=BorderStyle.FixedSingle,UseSystemPasswordChar=secret,MaxLength=4096};
    c.Controls.Add(box);return box;
 }
 public Desk(){
    Text="MIRT Desktop  /  Titanium";Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
    AutoScaleDimensions=new SizeF(96,96);AutoScaleMode=AutoScaleMode.Dpi;BackColor=bg;ForeColor=txt;
    StartPosition=FormStartPosition.CenterScreen;ClientSize=new Size(1010,655);MinimumSize=new Size(930,645);
    var side=new Panel{Location=new Point(0,0),Size=new Size(224,655),Anchor=AnchorStyles.Left|AnchorStyles.Top|AnchorStyles.Bottom,BackColor=panel};Controls.Add(side);
    using(var res=Assembly.GetExecutingAssembly().GetManifestResourceStream("MirtMark"))
    using(var pic=Image.FromStream(res))side.Controls.Add(new PictureBox{Image=new Bitmap(pic),Location=new Point(20,24),Size=new Size(63,63),SizeMode=PictureBoxSizeMode.Zoom});
    Caption(side,"MIRT",96,20,115,43,21,txt,true);Caption(side,"TITANIUM",98,57,115,23,9,pink,true);
    Caption(side,"WORKSPACE",20,108,178,26,9,ice,true);
    Btn(side,"New chat",18,145,188,()=>{if(!busy){talk.Clear();input.Clear();lastReply="";save.Visible=false;Welcome();}});
    Btn(side,"My projects",18,194,188,()=>Do("projects"));
    Btn(side,"File receipts",18,243,188,()=>Do("work"));
    Btn(side,"Core wallet",18,292,188,()=>Do("wallet"));
    Caption(side,"TOOLS",20,354,175,26,9,ice,true);
    Btn(side,"AI connection",18,389,188,Settings);
    Btn(side,"System check",18,438,188,()=>Do("status"));
    Btn(side,"All commands",18,487,188,()=>Do("help"));
    var foot=Caption(side,"1.1    /    Windows x64",22,596,181,32,9,muted);foot.Anchor=AnchorStyles.Bottom|AnchorStyles.Left;
    Caption(this,"Workspace",252,13,300,48,20,txt,true);
    state=Caption(this,"Local mode",758,21,220,31,10,ice,true);state.Anchor=AnchorStyles.Right|AnchorStyles.Top;state.TextAlign=ContentAlignment.MiddleRight;
    var tip=Caption(this,"Create local projects, check your tools or ask a connected model.",254,60,712,28,10,muted);tip.Anchor=AnchorStyles.Top|AnchorStyles.Left|AnchorStyles.Right;
    talk=new RichTextBox{Location=new Point(255,109),Size=new Size(723,345),ReadOnly=true,BackColor=bg,ForeColor=txt,BorderStyle=BorderStyle.None,DetectUrls=false,Font=new Font("Segoe UI",11),Anchor=AnchorStyles.Left|AnchorStyles.Top|AnchorStyles.Bottom|AnchorStyles.Right,ScrollBars=RichTextBoxScrollBars.Vertical};
    Controls.Add(talk);
    int x=255;
    foreach(string t in new[]{"Notes app","Expense tracker","Task list","Docker status"}){
       string cmd=t;
       int width=t=="Expense tracker"?151:t=="Docker status"?137:112;
       var b=Btn(this,t,x,473,width,()=>Do(cmd));b.Anchor=AnchorStyles.Bottom|AnchorStyles.Left;x+=width+8;
    }
    save=Btn(this,"Save reply",850,473,128,SaveReply);save.Anchor=AnchorStyles.Bottom|AnchorStyles.Right;save.Visible=false;
    input=Field(this,"",255,538,610);input.Multiline=true;input.Height=57;input.MaxLength=12000;input.ScrollBars=ScrollBars.Vertical;input.Anchor=AnchorStyles.Bottom|AnchorStyles.Left|AnchorStyles.Right;
    send=Btn(this,"Send",878,538,100,()=>Do(input.Text),true);send.Height=57;send.Anchor=AnchorStyles.Bottom|AnchorStyles.Right;
    input.KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Enter&&!e.Shift){e.SuppressKeyPress=true;Do(input.Text);}};
    var hint=Caption(this,"Enter to send   /   Shift + Enter for a new line   /   AI and custom commands ask first",255,601,720,36,9,muted);
    hint.Anchor=AnchorStyles.Bottom|AnchorStyles.Left|AnchorStyles.Right;
    Shown+=(s,e)=>input.Focus();Welcome();
 }
 void Welcome(){
    Say("MIRT","What would you like to make?\n\nTry “খরচের হিসাব বানাও” or “make a task list”. I can create a working app on your PC without an API key.\n\nFor local commands, try “cmd dir”, “docker ps” or “ubuntu version”. Use the AI connection for other requests.\n\nCore wallet requires a separate build. No live mainnet is configured.",ice);
 }
 void Say(string author,string text,Color color){
    if(IsDisposed)return;
    if(talk.TextLength>140000)talk.Clear();
    talk.SelectionStart=talk.TextLength;talk.SelectionLength=0;
    talk.SelectionColor=color;talk.SelectionFont=new Font("Segoe UI",9,FontStyle.Bold);
    talk.AppendText(author+"    "+DateTime.Now.ToString("HH:mm")+"\n");
    talk.SelectionColor=txt;talk.SelectionFont=new Font("Segoe UI",11);
    talk.AppendText(text.Trim()+"\n\n");talk.SelectionStart=talk.TextLength;talk.ScrollToCaret();
 }
 bool Confirm(string title,string msg){
    return MessageBox.Show(this,msg,title,MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)==DialogResult.Yes;
 }
 void Settings(){
    if(busy)return;
    using(var w=new Form{Text="AI connection",BackColor=bg,ForeColor=txt,ClientSize=new Size(616,423),StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false}){
      Caption(w,"Chat completions endpoint",22,15,554,30,11,ice,true);
      var url=Field(w,endpoint,23,52,565);
      Caption(w,"Model name",22,90,554,26,10,txt);var name=Field(w,model,23,123,565);
      Caption(w,"API key   /   optional for a local model",22,164,554,27,10,txt);var token=Field(w,"",23,198,565,true);
      Caption(w,"Use a compatible local server or an HTTPS endpoint you trust. This app keeps settings in memory only. Saving with an empty key clears the previous key. A provider may charge you.",22,245,565,80,10,muted);
      Btn(w,"Local URL",23,351,145,()=>{url.Text="http://127.0.0.1:11434/v1/chat/completions";token.Clear();});
      Btn(w,"Apply",430,351,158,()=>{try{
         Engine.Endpoint(url.Text);if(name.Text.Trim().Length==0)throw new Exception("Enter the name of a model you have installed or enabled.");
         endpoint=url.Text.Trim();model=name.Text.Trim();key=token.Text;state.Text="AI configured";w.Close();
      }catch(Exception ex){MessageBox.Show(w,ex.Message);}},true);
      w.ShowDialog(this);
    }
 }
 void SaveReply(){
   try{
    if(lastReply=="")return;
    using(var picker=new SaveFileDialog{Filter="Text|*.txt|HTML source|*.html|Python source|*.py|JavaScript source|*.js",FileName="reply",RestoreDirectory=true}){
       if(picker.ShowDialog(this)!=DialogResult.OK)return;
       string code=lastReply.Trim();if(code.StartsWith("~~~")||code.StartsWith(new string((char)96,3))){
         string fence=code.Substring(0,3);int i=code.IndexOf('\n');if(i>=0&&code.EndsWith(fence)&&i+1<code.Length-3)code=code.Substring(i+1,code.Length-i-4);
       }
       using(var f=new FileStream(picker.FileName,FileMode.CreateNew,FileAccess.Write))
       using(var writer=new StreamWriter(f,new UTF8Encoding(false)))writer.Write(code);
       Say("SAVED","Review generated code before opening or running it.\n"+picker.FileName,ice);
    }
   }catch(Exception e){Say("SAVE",e.Message,pink);}
 }
 async void Do(string message){
    if(busy||String.IsNullOrWhiteSpace(message))return;
    string raw=message.Trim(),action=Engine.Intent(raw);
    if(input.Text.Trim()==raw)input.Clear();
    busy=true;send.Enabled=false;state.Text="Working…";
    try{
       Say("YOU",action=="manual"?"Custom CMD request":raw,pink);
       string result="";
       if(action=="help")result=Engine.Help;
       else if(action=="status")result=Engine.Status();
       else if(action=="work"){using(var w=new Work()){w.StartPosition=FormStartPosition.CenterParent;w.ShowDialog(this);}return;}
       else if(action=="wallet"){
          string core=Engine.Core();
          if(core==null)result="MIRT Core is not installed here. Wallet binaries must be compiled from the separate source package. No account or balance was created.";
          else if(Confirm("Open MIRT Core",core+"\n\nOpen the installed wallet in isolated regtest mode?")){Process.Start(core,"-regtest");result="Requested a local regtest wallet. Test units have no monetary value.";}else return;
       }
       else if(action=="ai"){
          if(model==""){result="Choose AI connection, enter your endpoint and model, then send your question starting with ai.";}
          else{
            string question=raw.Substring(raw.IndexOfAny(new[]{' ','\n','\r','\t'})+1).Trim();
            if(!Confirm("Send this prompt?","Endpoint\n"+endpoint+"\nModel   "+model+"\n\nOnly the typed prompt is sent. A configured API key accompanies the request. A provider may charge you.\n\n"+question.Substring(0,Math.Min(500,question.Length))+(question.Length>500?"…":"")))return;
            result=await Engine.Ask(endpoint,model,key,question);
            lastReply=result;save.Visible=true;
          }
       }else if(action=="unknown"){result="I could not match that offline request. Type help for supported actions or use ai followed by your question. No command was executed.";}
       else{
          Directory.CreateDirectory(Engine.Root);
          if(action=="projects"){Process.Start("explorer.exe","\""+(Engine.Last??Engine.Root)+"\"");return;}
          if(action=="EXPENSES"||action=="TASKS"||action=="NOTES"){
             string dir=Engine.Generate(Engine.Root,action);
             result="Created your app. Open My projects and double-click index.html.\n\n"+dir+"\n\nA Dockerfile is included for optional local hosting. You can also use the app offline.";
          }else if(action=="folder"){result="Folder created\n"+Engine.MakeFolder(Engine.Root,raw);}
          else{
             if(action=="manual"&&!Confirm("Run as your Windows user?","This is a real command with access to your Windows account. It can modify or delete files outside the project. Only run commands you understand.\n\nFolder\n"+Engine.Root+"\n\nExact CMD input\n"+Engine.Manual(raw)))return;
             if((action=="docker-start"||action=="docker-run"||action=="docker-stop"||action=="docker-build")&&!Confirm("Docker action","Run "+raw+"?\n\n"+(action=="docker-start"?"Start Docker Desktop.":"Latest project\n"+Engine.Last+"\nA build may download an image and use network and disk. Only run a Dockerfile you trust. The preview binds to localhost port 18088.")))return;
             result=await Task.Run(()=>Engine.Tool(action,raw,Engine.Root));
          }
       }
       Say(action=="ai"?"AI":"MIRT",result,ice);
    }catch(Exception e){Say("CHECK",action=="ai"?"AI request failed. Check that your model is running and the endpoint and model name are correct.":e.Message,pink);}
    finally{busy=false;if(!IsDisposed){state.Text=model==""?"Local mode":"AI configured";send.Enabled=true;input.Focus();}}
 }
 static int Self(){
   string dir=Path.Combine(Path.GetTempPath(),"MIRT-check-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(dir);
   try{
    if(Engine.Intent("খরচের হিসাব বানাও")!="EXPENSES"||Engine.Intent("নোট বানাও")!="NOTES"||Engine.Intent("task list")!="TASKS"||Engine.Intent("docker ps")!="docker-ps"||Engine.Intent("ubuntu version")!="kernel"||Engine.Intent("cmd dir & exit")!="unknown")return 31;
    if(!Engine.Tool("ver","cmd ver",dir).StartsWith("Exit 0")||!Engine.Tool("manual","/cmd echo mirt-ok",dir).Contains("mirt-ok"))return 32;
    if(!Directory.Exists(Engine.MakeFolder(dir,"mkdir New project")))return 33;
    try{Engine.MakeFolder(dir,"mkdir ..\\outside");return 34;}catch(ArgumentException){}
    foreach(var t in new[]{"TASKS","NOTES","EXPENSES"}){
       var path=Engine.Generate(dir,t);string html=File.ReadAllText(Path.Combine(path,"index.html"));
       if(!html.Contains(t)||html.Contains("__ID__")||!File.Exists(Path.Combine(path,"Dockerfile")))return 35;
    }
    if(Engine.Decode("{\"choices\":[{\"message\":{\"content\":\"ok\"}}]}")!="ok")return 36;
    try{Engine.Endpoint("http://example.org/v1/chat/completions");return 37;}catch(ArgumentException){}
    try{Engine.Manual("/cmd echo a\nsecond");return 38;}catch(ArgumentException){}
    if(Receipt.Test()!=0)return 39;
    return 0;
   }finally{Directory.Delete(dir,true);}
 }
 [STAThread] public static int Main(string[] args){
   try{
    if(args.Length==1&&args[0]=="--self-test")return Self();
    if(args.Length==2&&args[0]=="--api-test"){
       Uri u=Engine.Endpoint(args[1]);if(u.Host!="127.0.0.1")return 52;
       return Engine.Ask(args[1],"protocol-check","","ping").GetAwaiter().GetResult()=="ack"?0:53;
    }
    if(args.Length>0&&args[0]=="--work"){return Work.Main(new string[0]);}
    Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
    using(var form=new Desk()){
     if(args.Length>0&&args[0]=="--ui-test"){
       form.Opacity=0;form.Show();Application.DoEvents();if(!form.talk.Text.Contains("What would you like"))return 57;
       using(var bitmap=new Bitmap(form.Width,form.Height)){
         form.DrawToBitmap(bitmap,new Rectangle(Point.Empty,bitmap.Size));
         if(args.Length==2)using(var f=new FileStream(args[1],FileMode.CreateNew,FileAccess.Write))bitmap.Save(f,System.Drawing.Imaging.ImageFormat.Png);
       }
       return 0;
     }
     Application.Run(form);return 0;
    }
   }catch(Exception ex){if(args.Length==0)MessageBox.Show(ex.Message,"MIRT Desktop");return 50;}
 }
}
