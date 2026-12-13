using System.Windows.Forms;
using System.Data;
using System.Drawing;
using Npgsql;

namespace HastaneYonetimSistemi;

internal static class Arayuz
{
    public static readonly Color Lacivert=Color.FromArgb(21,51,76);
    public static readonly Color Mavi=Color.FromArgb(31,104,132);
    public static readonly Color Zemin=Color.FromArgb(241,245,249);
    public static readonly Color Yazi=Color.FromArgb(30,45,61);
    public static readonly Color Soluk=Color.FromArgb(91,111,131);
    public static Button Dugme(string yazi, Action islem, bool ana=false, int genislik=110)
    {
        var b=new Button { Text=yazi, Width=genislik, Height=37, FlatStyle=FlatStyle.Flat,
            BackColor=ana?Mavi:Color.White, ForeColor=ana?Color.White:Yazi, Cursor=Cursors.Hand, Margin=new Padding(0,0,8,6), Font=new Font("Segoe UI",10,FontStyle.Bold) };
        b.FlatAppearance.BorderColor=ana?Mavi:Color.FromArgb(191,205,218);
        b.Click+=(_,_)=>islem();return b;
    }
    public static Label Etiket(string text,int boyut=10,bool kalin=false)=>new(){Text=text,AutoSize=true,ForeColor=Yazi,Font=new Font("Segoe UI",boyut,kalin?FontStyle.Bold:FontStyle.Regular),Margin=new Padding(0,3,0,5)};
    public static ComboBox Secim(string tablo,string? yeniRol=null)
    {
        var cb=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Dock=DockStyle.Fill,IntegralHeight=false,DropDownHeight=300,DropDownWidth=650};
        cb.DataSource=Veritabani.Secenekler(tablo,yeniRol);cb.DisplayMember="etiket";cb.ValueMember="id";cb.SelectedIndex=-1;return cb;
    }
    public static void Hata(Exception ex)
    {
        string mesaj=ex is PostgresException p? p.MessageText+(p.ConstraintName is null?"":"\nKısıt: "+p.ConstraintName):ex.Message;
        MessageBox.Show(mesaj,"İşlem başarısız",MessageBoxButtons.OK,MessageBoxIcon.Warning);
    }
    public static void Bilgi(string mesaj)=>MessageBox.Show(mesaj,"Hastane Yönetim Sistemi",MessageBoxButtons.OK,MessageBoxIcon.Information);
    public static DataGridView Izgara()=>new(){Dock=DockStyle.Fill,ReadOnly=true,AllowUserToAddRows=false,AllowUserToDeleteRows=false,AutoGenerateColumns=true,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.AllCells,SelectionMode=DataGridViewSelectionMode.FullRowSelect,MultiSelect=false,BackgroundColor=Color.White,BorderStyle=BorderStyle.None,RowHeadersVisible=false,EnableHeadersVisualStyles=false,ColumnHeadersHeight=37,ColumnHeadersDefaultCellStyle=new DataGridViewCellStyle{BackColor=Lacivert,ForeColor=Color.White,Font=new Font("Segoe UI",10,FontStyle.Bold)},DefaultCellStyle=new DataGridViewCellStyle{Font=new Font("Segoe UI",10),SelectionBackColor=Color.FromArgb(212,234,242),SelectionForeColor=Yazi,ForeColor=Yazi,Padding=new Padding(3,0,3,0)},AlternatingRowsDefaultCellStyle=new DataGridViewCellStyle{BackColor=Color.FromArgb(246,249,252)},RowTemplate={Height=32}};
    public static TableLayoutPanel FormTablosu()=>new(){Dock=DockStyle.Fill,ColumnCount=2,AutoScroll=true,Padding=new Padding(18),ColumnStyles={new ColumnStyle(SizeType.Absolute,170),new ColumnStyle(SizeType.Percent,100)}};
    public static void Satir(TableLayoutPanel p,string ad,Control c,int yukseklik=42)
    {
        int r=p.RowCount++;p.RowStyles.Add(new RowStyle(SizeType.Absolute,yukseklik));
        var l=Etiket(ad);l.Anchor=AnchorStyles.Left;l.AutoEllipsis=true;
        c.Margin=new Padding(4,4,4,5);c.Dock=DockStyle.Fill;p.Controls.Add(l,0,r);p.Controls.Add(c,1,r);
    }
}

internal sealed class BaglantiForm : Form
{
    private readonly TextBox host=new(){Text="localhost"};
    private readonly TextBox port=new(){Text="5432"};
    private readonly TextBox db=new(){Text="hastane_yonetim_sistemi",PlaceholderText="Valentina Studio'daki veritabanı adı"};
    private readonly TextBox user=new(){Text="postgres"};
    private readonly TextBox pass=new(){UseSystemPasswordChar=true};
    private readonly Button baglan;
    public BaglantiForm()
    {
        Text="PostgreSQL Bağlantısı";ClientSize=new Size(570,390);MinimumSize=new Size(550,425);StartPosition=FormStartPosition.CenterScreen;Font=new Font("Segoe UI",10);BackColor=Color.White;FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=false;
        var p=Arayuz.FormTablosu();
        Arayuz.Satir(p,"Sunucu",host);Arayuz.Satir(p,"Port",port);Arayuz.Satir(p,"Veritabanı",db);Arayuz.Satir(p,"Kullanıcı",user);Arayuz.Satir(p,"Parola",pass);
        var baslik=new Label{Text="Hastane ve Staj Yönetim Sistemi",Font=new Font("Segoe UI",17,FontStyle.Bold),ForeColor=Color.White,BackColor=Arayuz.Lacivert,Dock=DockStyle.Top,Height=62,TextAlign=ContentAlignment.MiddleCenter};
        var alt=new FlowLayoutPanel{Dock=DockStyle.Bottom,Height=66,Padding=new Padding(18,8,0,0),FlowDirection=FlowDirection.RightToLeft};
        baglan=Arayuz.Dugme("Bağlan",Baglan,true,130);var iptal=Arayuz.Dugme("Çıkış",()=>Close());alt.Controls.Add(baglan);alt.Controls.Add(iptal);
        Controls.Add(p);Controls.Add(alt);Controls.Add(baslik);AcceptButton=baglan;CancelButton=iptal;
    }
    private void Baglan()
    {
        try
        {
            if(string.IsNullOrWhiteSpace(host.Text)||string.IsNullOrWhiteSpace(db.Text)||string.IsNullOrWhiteSpace(user.Text)||!int.TryParse(port.Text,out int p)||p<1||p>65535) throw new InvalidOperationException("Sunucu, port, veritabanı ve kullanıcı bilgilerini kontrol edin.");
            baglan.Enabled=false;UseWaitCursor=true;
            Veritabani.Baglan(host.Text.Trim(),p,db.Text.Trim(),user.Text.Trim(),pass.Text);
            DialogResult=DialogResult.OK;Close();
        }
        catch(Exception ex){Arayuz.Hata(ex);}
        finally{UseWaitCursor=false;baglan.Enabled=true;}
    }
}
