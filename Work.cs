// MIRT Work for Windows. MIT, see COPYING. Uses only .NET Framework.
using System;
using System.IO;
using System.Drawing;
using System.Text;
using System.Text.RegularExpressions;
using System.Security.Cryptography;
using System.Windows.Forms;
using System.Reflection;
using System.Globalization;
using System.Threading.Tasks;
#if MIRT_DESKTOP
[assembly:AssemblyTitle("MIRT Desktop")]
[assembly:AssemblyVersion("1.1.0.0")]
#else
[assembly:AssemblyTitle("MIRT Work")]
[assembly:AssemblyVersion("1.0.0.0")]
#endif

sealed class Receipt {
    public string Digest="", Address="";
    public long Count, Atoms;
    static readonly CultureInfo Inv=CultureInfo.InvariantCulture;
    public static bool Payee(string a) {
        // Native v0 P2WPKH, 32 five-bit groups plus 6 checksum characters.
        int k=a.LastIndexOf('1');
        if(k<1 || a.Length!=k+40 || a[k+1]!='q')return false;
        string h=a.Substring(0,k);
        if(!(h=="mirt"||h=="rmirt"||h=="tmirt"||h=="tmirt4"||h=="smirt"))return false;
        uint s=1;
        foreach(char c in h)s=Step(s,c>>5);
        s=Step(s,0);
        foreach(char c in h)s=Step(s,c&31);
        foreach(char c in a.Substring(k+1)){
            int i="qpzry9x8gf2tvdw0s3jn54khce6mua7l".IndexOf(c);
            if(i<0)return false;
            s=Step(s,i);
        }
        return s==1;
    }
    static uint Step(uint x,int c) {
        uint n=x>>25;
        uint[] gen={0x3b6a57b2,0x26508e6d,0x1ea119fa,0x3d4233dd,0x2a1462b3};
        x=((x&33554431)<<5)^(uint)c;
        for(int j=0;j<5;j++)if(((n>>j)&1)==1)x^=gen[j];
        return x;
    }
    void Validate() {
        if(Count<0 || Atoms<0 || Atoms>27000000000000000L ||
            (Atoms==0 ? Address.Length!=0 : !Payee(Address)))
            throw new InvalidDataException("Use a valid MIRT native SegWit address with a positive amount, or leave both fields empty.");
    }
    public static Receipt Scan(string file,string address,string amount) {
        Receipt r=new Receipt(); r.Address=address.Trim();amount=amount.Trim();
        if(amount!=""){
            if(!Regex.IsMatch(amount,@"\A[0-9]{1,9}(?:\.[0-9]{1,8})?\z"))throw new InvalidDataException("Enter up to eight decimal places using a dot.");
            r.Atoms=(long)(decimal.Parse(amount,Inv)*100000000M);
        }
        r.Validate();
        using(var input=new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.Read,131072,FileOptions.SequentialScan))
        using(var sha=SHA256.Create()){
            r.Count=input.Length;
            r.Digest=BitConverter.ToString(sha.ComputeHash(input)).Replace("-","").ToLowerInvariant();
            if(input.Position!=r.Count||input.Length!=r.Count)throw new IOException("File changed during hashing.");
        }
        return r;
    }
    public string Text() {
        return "MIRT-WORK/1\nsha256="+Digest+"\nbytes="+Count.ToString(Inv)+"\naddress="+Address+"\natoms="+Atoms.ToString(Inv)+"\n";
    }
    public string Amount {get{return (Atoms/100000000M).ToString("0.########",Inv);}}
    public void Save(string path) {
        byte[] bytes=Encoding.ASCII.GetBytes(Text());
        using(var f=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None))f.Write(bytes,0,bytes.Length);
    }
    public static Receipt Load(string path){
        string text;
        using(var f=File.OpenRead(path)){
            if(f.Length>512)throw new InvalidDataException("Receipt too large.");
            byte[] buf=new byte[(int)f.Length];
            using(var b=new BinaryReader(f))text=Encoding.ASCII.GetString(b.ReadBytes(buf.Length));
        }
        Match m=Regex.Match(text,@"\AMIRT-WORK/1\nsha256=([0-9a-f]{64})\nbytes=(0|[1-9][0-9]{0,18})\naddress=([a-z0-9]{0,90})\natoms=(0|[1-9][0-9]{0,16})\n\z");
        if(!m.Success)throw new InvalidDataException("Receipt is invalid. Check the original file.");
        Receipt r=new Receipt{Digest=m.Groups[1].Value,Count=long.Parse(m.Groups[2].Value,Inv),Address=m.Groups[3].Value,Atoms=long.Parse(m.Groups[4].Value,Inv)};
        r.Validate();return r;
    }
    public bool Matches(Receipt b){return b.Count==Count&&b.Digest==Digest;}
    public static int Test(){
        string tmp=Path.Combine(Path.GetTempPath(),"mirt-work-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tmp);string path=Path.Combine(tmp,"content"),file=path+".mirtwork";
        try{
            File.WriteAllBytes(path,new byte[]{97,98,99});
            var r=Scan(path,"","");
            if(r.Digest!="ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad")return 11;
            r.Save(file);if(!Load(file).Matches(r))return 12;
            try{r.Save(file);return 13;}catch(IOException){}
            File.WriteAllBytes(path,new byte[]{97,98,100});if(Load(file).Matches(Scan(path,"","")))return 14;
            string test="rmirt1"+new string('q',33)+"gtv7t3";
            if(!Payee(test)||Payee(test+"x")||Payee(test.Substring(0,test.Length-1)+"a"))return 15;
            var paid=Scan(path,test,"0.10");if(paid.Atoms!=10000000)return 16;
            try{Scan(path,test,"270000000.00000001");return 17;}catch(InvalidDataException){}
            File.WriteAllText(file,paid.Text(),new UTF8Encoding(false));
            if(Load(file).Atoms!=paid.Atoms)return 18;
            File.AppendAllText(file,"extra");
            try{Load(file);return 19;}catch(InvalidDataException){}
            return 0;
        }finally{File.Delete(path);File.Delete(file);Directory.Delete(tmp);}
    }
}
sealed class Work : Form {
    Color bg=Color.FromArgb(14,15,20), ink=Color.FromArgb(242,240,248), dim=Color.FromArgb(176,178,198),
          rose=Color.FromArgb(248,206,227), ice=Color.FromArgb(175,228,248), surface=Color.FromArgb(30,32,43);
    TextBox address,amount,result;
    Label state;
    Button create,verify,copy;
    string hash="";
    bool busy;
    Label Caption(string s,int x,int y,int wide,int height,float size,Color c,bool bold){
        var l=new Label{Text=s,Location=new Point(x,y),Size=new Size(wide,height),ForeColor=c,Font=new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular),UseMnemonic=false,TextAlign=ContentAlignment.MiddleLeft};
        Controls.Add(l);return l;
    }
    TextBox Field(int x,int y,int width){
        var p=new Panel{Location=new Point(x,y),Size=new Size(width,42),BackColor=surface};
        var b=new TextBox{Location=new Point(11,10),Width=width-22,BackColor=surface,ForeColor=ink,BorderStyle=BorderStyle.None,Font=new Font("Consolas",10.5f)};
        p.Controls.Add(b);Controls.Add(p);return b;
    }
    Button ActionButton(string text,int x,int y,int width,Color color,Color fg){
        var b=new Button{Text=text,Location=new Point(x,y),Size=new Size(width,44),BackColor=color,ForeColor=fg,FlatStyle=FlatStyle.Flat,Font=new Font("Segoe UI",10,FontStyle.Bold),Cursor=Cursors.Hand,UseVisualStyleBackColor=false};
        b.FlatAppearance.BorderSize=0;Controls.Add(b);return b;
    }
    public Work(){
        Text="MIRT Work   /   Offline file verification";
        Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        BackColor=bg;ForeColor=ink;ClientSize=new Size(770,567);StartPosition=FormStartPosition.CenterScreen;
        AutoScaleDimensions=new SizeF(96,96);AutoScaleMode=AutoScaleMode.Dpi;
        FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;
        using(var s=Assembly.GetExecutingAssembly().GetManifestResourceStream("MirtMark"))
        using(var source=Image.FromStream(s)){
            Controls.Add(new PictureBox{Location=new Point(32,22),Size=new Size(86,86),SizeMode=PictureBoxSizeMode.Zoom,Image=new Bitmap(source)});
        }
        Caption("MIRT Work",136,21,350,45,22,ink,true);
        Caption("File receipts   /   SHA-256",139,65,370,27,11,dim,false);
        Caption("OFFLINE    /    FREE",585,36,160,28,10,ice,true);
        Caption("Choose a delivery to create a receipt, or verify a receipt against the file you received.",34,121,708,32,11,ink,false);
        Caption("Receiving address   ·   optional",34,169,485,24,10,dim,false);
        Caption("MIRT   ·   optional",564,169,170,24,10,dim,false);
        address=Field(34,198,516);address.MaxLength=90;
        amount=Field(564,198,172);amount.MaxLength=18;
        create=ActionButton("Create a receipt",34,260,340,rose,bg);
        verify=ActionButton("Verify a delivery",388,260,348,ice,bg);
        state=Caption("Ready",34,321,520,42,12,ice,true);
        copy=ActionButton("Copy SHA-256",576,320,160,surface,ink);copy.Visible=false;
        result=new TextBox{Location=new Point(34,380),Size=new Size(702,91),ReadOnly=true,Multiline=true,Font=new Font("Consolas",11),ForeColor=ink,BackColor=bg,BorderStyle=BorderStyle.None,ScrollBars=ScrollBars.None,Text="Leave both fields blank for a free receipt.\r\nNo file uploads, network connections or wallet keys."};
        Controls.Add(result);
        Caption("A match confirms file content only. Check the recipient separately. This app never sends money.\nA payment request can be reviewed in MIRT Core after network activation.",34,482,710,62,10,dim,false);
        create.Click+=async (sender,e)=>await Run(true);
        verify.Click+=async (sender,e)=>await Run(false);
        copy.Click+=(sender,e)=>{try{if(hash!="")Clipboard.SetText(hash);state.Text="SHA-256 copied";}catch{state.Text="Select the hash to copy it manually.";}}; 
        FormClosing+=(sender,e)=>{if(busy)e.Cancel=true;};
    }
    string Pick(string title,string filter){
        using(var d=new OpenFileDialog{Title=title,Filter=filter,CheckFileExists=true,Multiselect=false,RestoreDirectory=true}){
            return d.ShowDialog(this)==DialogResult.OK?d.FileName:null;
        }
    }
    async Task Run(bool writing){
        if(busy)return;
        busy=true;create.Enabled=verify.Enabled=address.Enabled=amount.Enabled=false;copy.Visible=false;
        result.Clear();hash="";state.ForeColor=ice;state.Text="Choose a file";
        try{
            Receipt expected=null;
            if(!writing){
                string rp=Pick("Select receipt","MIRT Work|*.mirtwork");
                if(rp==null){state.Text="Cancelled";return;}
                expected=Receipt.Load(rp);address.Clear();amount.Clear();
            }
            string path=Pick("Select delivery","All files|*.*");
            if(path==null){state.Text="Cancelled";return;}
            string a=writing?address.Text:"",n=writing?amount.Text:"";
            state.Text="Computing SHA-256 on this device...";
            Receipt actual=await Task.Run(()=>Receipt.Scan(path,a,n));
            if(writing){
                using(var d=new SaveFileDialog{FileName=Path.GetFileName(path)+".mirtwork",DefaultExt="mirtwork",Filter="MIRT Work|*.mirtwork",RestoreDirectory=true}){
                    if(d.ShowDialog(this)!=DialogResult.OK){state.Text="Cancelled";return;}
                    actual.Save(d.FileName);
                }
                expected=actual;state.Text="Receipt saved";
            }else if(!expected.Matches(actual)){
                state.ForeColor=rose;state.Text="Mismatch   /   Check the original delivery";
                result.Text="Expected\r\n"+expected.Digest+"\r\nReceived\r\n"+actual.Digest;return;
            }else state.Text="File matches this receipt";
            hash=actual.Digest;copy.Visible=true;
            result.Text=hash+"\r\n"+actual.Count.ToString("N0")+" bytes\r\n"+(expected.Atoms==0?"No payment requested":"Unsigned request   "+expected.Amount+" MIRT\r\n"+expected.Address);
        }catch(Exception e){state.Text="Could not finish";state.ForeColor=rose;result.Text=e.Message;}
        finally{busy=false;create.Enabled=verify.Enabled=address.Enabled=amount.Enabled=true;}
    }
    [STAThread] public static int Main(string[] args){
        if(args.Length==1&&args[0]=="--self-test"){try{return Receipt.Test();}catch{return 20;}}
        if(args.Length==3&&args[0]=="--check"){try{return Receipt.Load(args[1]).Matches(Receipt.Scan(args[2],"",""))?0:1;}catch{return 2;}}
        if(args.Length==3&&args[0]=="--create"){try{Receipt.Scan(args[1],"","").Save(args[2]);return 0;}catch{return 2;}}
        Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
        using(var form=new Work()){
            if(args.Length==1&&args[0]=="--ui-test"){form.CreateControl();using(var bitmap=new Bitmap(form.Width,form.Height)){form.DrawToBitmap(bitmap,new Rectangle(Point.Empty,bitmap.Size));}return 0;}
            Application.Run(form);
        }
        return 0;
    }
}
