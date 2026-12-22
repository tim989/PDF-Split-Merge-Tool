using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;
using PdfSharp.Pdf;
using PdfSharp.Pdf.IO;

namespace PdfTool
{
    public class PageItem
    {
        public string Source; public int Page; public int Rotate;
        public PageItem(string s,int p){Source=s;Page=p;Rotate=0;}
    }

    public class MainForm : Form
    {
        private ListBox fileList;
        private TextBox rangeBox;
        private Label statusLabel;
        private ListView pageView;
        private ImageList thumbs;
        private List<PageItem> pages = new List<PageItem>();
        private CheckBox mixReverse;

        public MainForm()
        {
            Text = "PDF 分割／合併工具";
            ClientSize = new Size(1280, 860); // 固定大小修正_ClientSize狀態列不被切：1280x860是內容區，標題/標籤/狀態列左右上下都留邊
            FormBorderStyle = FormBorderStyle.Sizable;
            MaximizeBox = true; // 容器排版重寫：可放大縮小
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(245,248,250);
            Font = new Font("Microsoft JhengHei UI", 14F);
            MinimumSize = new Size(900,700);
            DoubleBuffered = true;
            AllowDrop = true;
            DragEnter += delegate(object s,DragEventArgs e){ if(e.Data.GetDataPresent(DataFormats.FileDrop)) e.Effect=DragDropEffects.Copy; };
            DragDrop += delegate(object s,DragEventArgs e){ AddFiles((string[])e.Data.GetData(DataFormats.FileDrop)); };

            Label title = new Label();
            title.Text = "PDF 分割／合併工具";
            title.Font = new Font("Microsoft JhengHei UI",26F,FontStyle.Bold);
            title.ForeColor = Color.White; title.BackColor = Color.FromArgb(0,105,180);
            title.TextAlign = ContentAlignment.MiddleCenter;
            title.Location = new Point(20,14); title.Size = new Size(1240,62);
            Controls.Add(title);

            TabControl tabs = new TabControl();
            tabs.Location = new Point(20,88); tabs.Size = new Size(1240,720);
            tabs.DrawMode = TabDrawMode.OwnerDrawFixed;
            tabs.ItemSize = new Size(244,44);
            tabs.SizeMode = TabSizeMode.Fixed;
            tabs.DrawItem += delegate(object sender, DrawItemEventArgs e){
                TabPage page = tabs.TabPages[e.Index];
                bool selected = e.Index == tabs.SelectedIndex;
                Color bg = e.Index == 0 ? (selected ? Color.FromArgb(0,105,180) : Color.FromArgb(205,228,245)) : e.Index == 1 ? (selected ? Color.FromArgb(45,140,80) : Color.FromArgb(210,238,218)) : e.Index == 2 ? (selected ? Color.FromArgb(220,120,30) : Color.FromArgb(250,230,205)) : e.Index == 3 ? (selected ? Color.FromArgb(130,80,180) : Color.FromArgb(232,220,248)) : (selected ? Color.FromArgb(0,140,150) : Color.FromArgb(205,240,240));
                using(SolidBrush brush = new SolidBrush(bg)) e.Graphics.FillRectangle(brush, e.Bounds);
                TextRenderer.DrawText(e.Graphics, page.Text, new Font("Microsoft JhengHei UI",15F,FontStyle.Bold), e.Bounds,
                    selected ? Color.White : Color.FromArgb(40,60,80),
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            };
            tabs.Font = new Font("Microsoft JhengHei UI",15F,FontStyle.Bold);
            Controls.Add(tabs);

            TabPage tabFiles = new TabPage("檔案清單");
            TabPage tabPages = new TabPage("頁面編排（縮圖）");
            TabPage tabCompress = new TabPage("壓縮");
            TabPage tabPdf2Jpg = new TabPage("PDF 轉 JPG");
            TabPage tabMp3 = new TabPage("MP3 分割合併");
            tabs.TabPages.Add(tabFiles); tabs.TabPages.Add(tabPages); tabs.TabPages.Add(tabCompress); tabs.TabPages.Add(tabPdf2Jpg); tabs.TabPages.Add(tabMp3);

            fileList = new ListBox();
            fileList.Location = new Point(16,16); fileList.Size = new Size(950,248); // 版面修正_按鈕不被切
            fileList.Font = new Font("Microsoft JhengHei UI",15F);
            fileList.AllowDrop = true;
            fileList.DragEnter += delegate(object s,DragEventArgs e){ if(e.Data.GetDataPresent(DataFormats.FileDrop)) e.Effect=DragDropEffects.Copy; };
            fileList.DragDrop += delegate(object s,DragEventArgs e){ AddFiles((string[])e.Data.GetData(DataFormats.FileDrop)); };
            fileList.DoubleClick += delegate { LoadPagesFromSelected(); tabs.SelectedTab = tabPages; };
            tabFiles.Controls.Add(fileList);

            Label hint = new Label();
            hint.Text = "拖放 PDF 到視窗即可加入；雙擊檔案開啟頁面編排。合併依清單順序，Mix 交錯穿插前兩個檔案。";
            hint.Location = new Point(16,270); hint.Size = new Size(950,32);
            tabFiles.Controls.Add(hint);

            Label rangeLabel = new Label();
            rangeLabel.Text = "抽取頁碼（例 1-3,5）：";
            rangeLabel.Location = new Point(16,306); rangeLabel.Size = new Size(260,36);
            tabFiles.Controls.Add(rangeLabel);
            rangeBox = new TextBox();
            rangeBox.Location = new Point(282,304); rangeBox.Size = new Size(280,38);
            rangeBox.BackColor = Color.FromArgb(242,244,247);
            rangeBox.Font = new Font("Microsoft JhengHei UI",15F);
            tabFiles.Controls.Add(rangeBox);

            mixReverse = new CheckBox();
            mixReverse.Text = "Mix 第二份倒序（背面掃描）";
            mixReverse.Location = new Point(590,306); mixReverse.Size = new Size(360,36);
            tabFiles.Controls.Add(mixReverse);

            string[] names = new string[]{"加入 PDF","移除選取","上移","下移","合併 PDF","Mix 混合","分割單頁","抽取頁碼","旋轉 90°","清空清單"};
            for(int i=0;i<names.Length;i++){
                Button b = MakeGlassButton(names[i]);
                b.Location = new Point(16+(i%6)*160, 352+(i/6)*64);
                b.Size = new Size(150,54);
                int idx=i; b.Click += delegate{ OnButton(idx); };
                tabFiles.Controls.Add(b);
            }

            thumbs = new ImageList(); thumbs.ImageSize = new Size(150,200); thumbs.ColorDepth = ColorDepth.Depth32Bit;
            pageView = new ListView();
            pageView.Location = new Point(16,16); pageView.Size = new Size(950,330); // 版面修正_按鈕不被切
            pageView.View = View.LargeIcon; pageView.LargeImageList = thumbs;
            pageView.Font = new Font("Microsoft JhengHei UI",13F);
            pageView.AllowDrop = true;
            pageView.ItemDrag += delegate(object s,ItemDragEventArgs e){ pageView.DoDragDrop(e.Item,DragDropEffects.Move); };
            pageView.DragEnter += delegate(object s,DragEventArgs e){ e.Effect = DragDropEffects.Move; };
            pageView.DragDrop += delegate(object s,DragEventArgs e){
                ListViewItem dragged = e.Data.GetData(typeof(ListViewItem)) as ListViewItem;
                if(dragged==null) return;
                Point pt = pageView.PointToClient(new Point(e.X,e.Y));
                ListViewItem target = pageView.GetItemAt(pt.X,pt.Y);
                int from = dragged.Index;
                int to = target==null ? pages.Count-1 : target.Index;
                if(from==to) return;
                PageItem item = pages[from]; pages.RemoveAt(from); pages.Insert(to,item);
                RefreshPageView(); pageView.Items[to].Selected = true;
            };
            tabPages.Controls.Add(pageView);

            Label pageHint = new Label();
            pageHint.Text = "拖拉縮圖調整順序；可刪除頁、旋轉單頁、加入其他 PDF 頁面，排好輸出新 PDF。";
            pageHint.Location = new Point(16,352); pageHint.Size = new Size(950,32);
            tabPages.Controls.Add(pageHint);

            string[] pnames = new string[]{"載入選取檔案頁面","加入 PDF 頁面","刪除選取頁","旋轉選取頁","頁面上移","頁面下移","輸出編排 PDF"};
            for(int i=0;i<pnames.Length;i++){
                Button b = MakeGlassButton(pnames[i]);
                b.Location = new Point(16+(i%4)*240, 388+(i/4)*58);
                b.Size = new Size(228,50);
                int idx=i; b.Click += delegate{ OnPageButton(idx); };
                tabPages.Controls.Add(b);
            }


            // 壓縮標籤頁（參照 ApowerCompress：左側分類、拖放區、壓縮強度、輸出格式、保存至）
            ListBox compressList = new ListBox();
            compressList.Location = new Point(190,16); compressList.Size = new Size(776,230);
            compressList.Font = new Font("Microsoft JhengHei UI",14F);
            compressList.AllowDrop = true;
            string compressMode = "PDF";
            Label compressTitle = new Label();
            compressTitle.Text = "拖放或點擊添加文檔（目前：壓縮 PDF 檔）";
            compressTitle.Location = new Point(190,252); compressTitle.Size = new Size(776,34);
            compressTitle.TextAlign = ContentAlignment.MiddleCenter;
            compressTitle.ForeColor = Color.FromArgb(0,105,180);
            tabCompress.Controls.Add(compressList); tabCompress.Controls.Add(compressTitle);
            string[] modes = new string[]{"壓縮圖片","壓縮影片","壓縮 PDF 檔"};
            for(int i=0;i<modes.Length;i++){
                Button mb = MakeGlassButton(modes[i]);
                mb.Location = new Point(16,16+i*92); mb.Size = new Size(160,76);
                string modeName = modes[i];
                mb.Click += delegate{
                    compressMode = modeName.Contains("圖片") ? "圖片" : modeName.Contains("影片") ? "影片" : "PDF";
                    compressTitle.Text = "拖放或點擊添加文檔（目前：" + modeName + "）";
                };
                tabCompress.Controls.Add(mb);
            }
            compressList.DragEnter += delegate(object sender,DragEventArgs e){ if(e.Data.GetDataPresent(DataFormats.FileDrop)) e.Effect=DragDropEffects.Copy; };
            compressList.DragDrop += delegate(object sender,DragEventArgs e){ foreach(string f in (string[])e.Data.GetData(DataFormats.FileDrop)) if(!compressList.Items.Contains(f)) compressList.Items.Add(f); };
            compressList.DoubleClick += delegate{
                OpenFileDialog d=new OpenFileDialog(); d.Multiselect=true;
                d.Filter = compressMode=="圖片" ? "圖片 (*.jpg;*.jpeg;*.png;*.bmp)|*.jpg;*.jpeg;*.png;*.bmp" : compressMode=="影片" ? "影片 (*.mp4;*.avi;*.mov;*.mkv)|*.mp4;*.avi;*.mov;*.mkv" : "PDF 檔案 (*.pdf)|*.pdf";
                if(d.ShowDialog()==DialogResult.OK) foreach(string f in d.FileNames) if(!compressList.Items.Contains(f)) compressList.Items.Add(f);
            };
            string[] cbtns = new string[]{"添加文檔","添加資料夾","清空列表"};
            for(int i=0;i<cbtns.Length;i++){
                Button cb = MakeGlassButton(cbtns[i]);
                cb.Location = new Point(190+i*210,290); cb.Size = new Size(196,50);
                int ci=i;
                cb.Click += delegate{
                    if(ci==0) compressList.DoubleClick += delegate{}; // placeholder no-op
                    if(ci==0){
                        OpenFileDialog d=new OpenFileDialog(); d.Multiselect=true;
                        d.Filter = compressMode=="圖片" ? "圖片 (*.jpg;*.jpeg;*.png;*.bmp)|*.jpg;*.jpeg;*.png;*.bmp" : compressMode=="影片" ? "影片 (*.mp4;*.avi;*.mov;*.mkv)|*.mp4;*.avi;*.mov;*.mkv" : "PDF 檔案 (*.pdf)|*.pdf";
                        if(d.ShowDialog()==DialogResult.OK) foreach(string f in d.FileNames) if(!compressList.Items.Contains(f)) compressList.Items.Add(f);
                    }else if(ci==1){
                        FolderBrowserDialog fd=new FolderBrowserDialog();
                        if(fd.ShowDialog()==DialogResult.OK){
                            string[] pats = compressMode=="圖片" ? new string[]{"*.jpg","*.jpeg","*.png","*.bmp"} : compressMode=="影片" ? new string[]{"*.mp4","*.avi","*.mov","*.mkv"} : new string[]{"*.pdf"};
                            foreach(string pat in pats) foreach(string f in Directory.GetFiles(fd.SelectedPath,pat)) if(!compressList.Items.Contains(f)) compressList.Items.Add(f);
                        }
                    }else compressList.Items.Clear();
                };
                tabCompress.Controls.Add(cb);
            }
            Label strengthLabel = new Label();
            strengthLabel.Text = "壓縮強度："; strengthLabel.Location = new Point(190,356); strengthLabel.Size = new Size(130,34);
            tabCompress.Controls.Add(strengthLabel);
            TrackBar strength = new TrackBar();
            strength.Location = new Point(326,352); strength.Size = new Size(360,42);
            strength.Minimum = 10; strength.Maximum = 90; strength.Value = 50; strength.TickFrequency = 10;
            tabCompress.Controls.Add(strength);
            Label strengthValue = new Label();
            strengthValue.Text = "50% 中等質量"; strengthValue.Location = new Point(696,356); strengthValue.Size = new Size(220,34);
            tabCompress.Controls.Add(strengthValue);
            strength.ValueChanged += delegate{
                string level = strength.Value<=30 ? "低質量" : strength.Value<=60 ? "中等質量" : "高質量";
                strengthValue.Text = strength.Value + "% " + level;
            };
            Label formatLabel = new Label();
            formatLabel.Text = "輸出格式："; formatLabel.Location = new Point(190,400); formatLabel.Size = new Size(130,34);
            tabCompress.Controls.Add(formatLabel);
            RadioButton keepFormat = new RadioButton();
            keepFormat.Text = "保持原格式"; keepFormat.Checked = true;
            keepFormat.Location = new Point(326,400); keepFormat.Size = new Size(170,34);
            tabCompress.Controls.Add(keepFormat);
            RadioButton jpgFormat = new RadioButton();
            jpgFormat.Text = "JPG"; jpgFormat.Location = new Point(506,400); jpgFormat.Size = new Size(100,34);
            tabCompress.Controls.Add(jpgFormat);
            Label saveLabel = new Label();
            saveLabel.Text = "保存至："; saveLabel.Location = new Point(16,452); saveLabel.Size = new Size(100,34);
            tabCompress.Controls.Add(saveLabel);
            RadioButton saveOrigin = new RadioButton();
            saveOrigin.Text = "原目錄"; saveOrigin.Location = new Point(120,452); saveOrigin.Size = new Size(110,34);
            tabCompress.Controls.Add(saveOrigin);
            RadioButton saveCustom = new RadioButton();
            saveCustom.Text = "自訂"; saveCustom.Checked = true;
            saveCustom.Location = new Point(236,452); saveCustom.Size = new Size(90,34);
            tabCompress.Controls.Add(saveCustom);
            TextBox savePathBox = new TextBox();
            savePathBox.Text = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
            savePathBox.Location = new Point(332,450); savePathBox.Size = new Size(430,36);
            savePathBox.BackColor = Color.FromArgb(242,244,247);
            tabCompress.Controls.Add(savePathBox);
            Button browseSave = MakeGlassButton("瀏覽");
            browseSave.Location = new Point(772,448); browseSave.Size = new Size(90,42);
            browseSave.Click += delegate{ FolderBrowserDialog fd=new FolderBrowserDialog(); if(fd.ShowDialog()==DialogResult.OK) savePathBox.Text=fd.SelectedPath; };
            tabCompress.Controls.Add(browseSave);
            Button doCompress = MakeGlassButton("壓縮");
            doCompress.Location = new Point(872,444); doCompress.Size = new Size(110,50);
            doCompress.Click += delegate{
                try{
                    if(compressList.Items.Count==0){ MessageBox.Show("先添加文檔。"); return; }
                    int done=0; long beforeTotal=0, afterTotal=0;
                    Cursor = Cursors.WaitCursor; doCompress.Enabled=false;
                    UpdateStatus("壓縮處理中，請稍候，大檔案需要一些時間…"); Application.DoEvents();
                    foreach(object item in compressList.Items){
                        string src=item.ToString();
                        string srcExt = Path.GetExtension(src).ToLower();
                        bool extOk = compressMode=="圖片" ? (srcExt==".jpg"||srcExt==".jpeg"||srcExt==".png"||srcExt==".bmp")
                                   : compressMode=="影片" ? (srcExt==".mp4"||srcExt==".avi"||srcExt==".mov"||srcExt==".mkv")
                                   : srcExt==".pdf";
                        if(!extOk) throw new Exception("清單裡有檔案跟目前模式（壓縮"+compressMode+"）不合："+Path.GetFileName(src)+"。先清空列表，再依模式重新添加。");
                        string dir = saveOrigin.Checked ? Path.GetDirectoryName(src) : savePathBox.Text;
                        if(!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                        string ext = (compressMode=="圖片" && jpgFormat.Checked) ? ".jpg" : Path.GetExtension(src);
                        string outPath = Path.Combine(dir, Path.GetFileNameWithoutExtension(src)+"_壓縮"+ext);
                        beforeTotal += new FileInfo(src).Length;
                        if(compressMode=="圖片") CompressImage(src,outPath,strength.Value);
                        else if(compressMode=="影片") CompressVideo(src,outPath,strength.Value);
                        else CompressPdfFile(src,outPath,strength.Value);
                        if(File.Exists(outPath)){ afterTotal += new FileInfo(outPath).Length; done++; }
                    }
                    Cursor = Cursors.Default; doCompress.Enabled=true;
                    MessageBox.Show("壓縮完成 "+done+" 個檔案\n原來 "+(beforeTotal/1024)+" KB → 現在 "+(afterTotal/1024)+" KB");
                    UpdateStatus("壓縮完成。");
                }catch(Exception ex){ Cursor = Cursors.Default; doCompress.Enabled=true; MessageBox.Show("壓縮失敗："+ex.Message,"PDF 工具",MessageBoxButtons.OK,MessageBoxIcon.Warning); }
            };
            tabCompress.Controls.Add(doCompress);


            // PDF 轉 JPG 標籤頁
            ListBox jpgList = new ListBox();
            jpgList.Location = new Point(16,16); jpgList.Size = new Size(950,300);
            jpgList.Font = new Font("Microsoft JhengHei UI",14F);
            jpgList.AllowDrop = true;
            jpgList.DragEnter += delegate(object sender,DragEventArgs e){ if(e.Data.GetDataPresent(DataFormats.FileDrop)) e.Effect=DragDropEffects.Copy; };
            jpgList.DragDrop += delegate(object sender,DragEventArgs e){ foreach(string f in (string[])e.Data.GetData(DataFormats.FileDrop)) if(f.ToLower().EndsWith(".pdf") && !jpgList.Items.Contains(f)) jpgList.Items.Add(f); };
            tabPdf2Jpg.Controls.Add(jpgList);
            Label jpgHint = new Label();
            jpgHint.Text = "拖放 PDF 進來，每一頁轉成一張 JPG，檔名為 原檔名_第N頁.jpg。";
            jpgHint.Location = new Point(16,326); jpgHint.Size = new Size(950,34);
            tabPdf2Jpg.Controls.Add(jpgHint);
            Label dpiLabel = new Label();
            dpiLabel.Text = "解析度 DPI："; dpiLabel.Location = new Point(16,368); dpiLabel.Size = new Size(150,36);
            tabPdf2Jpg.Controls.Add(dpiLabel);
            ComboBox dpiBox = new ComboBox();
            dpiBox.Items.AddRange(new object[]{"100","150","200","300"});
            dpiBox.SelectedItem = "200";
            dpiBox.DropDownStyle = ComboBoxStyle.DropDownList;
            dpiBox.Location = new Point(172,366); dpiBox.Size = new Size(140,38);
            dpiBox.BackColor = Color.FromArgb(242,244,247);
            tabPdf2Jpg.Controls.Add(dpiBox);
            Label jpgSaveLabel = new Label();
            jpgSaveLabel.Text = "保存至："; jpgSaveLabel.Location = new Point(340,368); jpgSaveLabel.Size = new Size(100,36);
            tabPdf2Jpg.Controls.Add(jpgSaveLabel);
            TextBox jpgSaveBox = new TextBox();
            jpgSaveBox.Text = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
            jpgSaveBox.Location = new Point(446,366); jpgSaveBox.Size = new Size(360,38);
            jpgSaveBox.BackColor = Color.FromArgb(242,244,247);
            tabPdf2Jpg.Controls.Add(jpgSaveBox);
            Button jpgBrowse = MakeGlassButton("瀏覽");
            jpgBrowse.Location = new Point(816,362); jpgBrowse.Size = new Size(100,46);
            jpgBrowse.Click += delegate{ FolderBrowserDialog fd=new FolderBrowserDialog(); if(fd.ShowDialog()==DialogResult.OK) jpgSaveBox.Text=fd.SelectedPath; };
            tabPdf2Jpg.Controls.Add(jpgBrowse);
            string[] jbtns = new string[]{"添加 PDF","清空列表","轉成 JPG"};
            for(int i=0;i<jbtns.Length;i++){
                Button jb = MakeGlassButton(jbtns[i]);
                jb.Location = new Point(16+i*240,420); jb.Size = new Size(228,54);
                int ji=i;
                jb.Click += delegate{
                    try{
                        if(ji==0){
                            OpenFileDialog d=new OpenFileDialog(); d.Multiselect=true; d.Filter="PDF 檔案 (*.pdf)|*.pdf";
                            if(d.ShowDialog()==DialogResult.OK) foreach(string f in d.FileNames) if(!jpgList.Items.Contains(f)) jpgList.Items.Add(f);
                        }else if(ji==1) jpgList.Items.Clear();
                        else{
                            if(jpgList.Items.Count==0){ MessageBox.Show("先添加 PDF。"); return; }
                            int dpi=int.Parse(dpiBox.SelectedItem.ToString());
                            if(!Directory.Exists(jpgSaveBox.Text)) Directory.CreateDirectory(jpgSaveBox.Text);
                            Cursor=Cursors.WaitCursor; jb.Enabled=false;
                            int total=0;
                            foreach(object item in jpgList.Items){
                                string src=item.ToString();
                                using(PdfiumViewer.PdfDocument doc=PdfiumViewer.PdfDocument.Load(src)){
                                    for(int pg=0;pg<doc.PageCount;pg++){
                                        UpdateStatus("轉換中："+Path.GetFileName(src)+" 第 "+(pg+1)+" / "+doc.PageCount+" 頁"); Application.DoEvents();
                                        System.Drawing.SizeF ps=doc.PageSizes[pg];
                                        int w=(int)(ps.Width/72.0*dpi); int h=(int)(ps.Height/72.0*dpi);
                                        using(Image img=doc.Render(pg,w,h,dpi,dpi,false))
                                        using(Bitmap bmp=new Bitmap(img))
                                            bmp.Save(Path.Combine(jpgSaveBox.Text,Path.GetFileNameWithoutExtension(src)+"_第"+(pg+1)+"頁.jpg"),System.Drawing.Imaging.ImageFormat.Jpeg);
                                        total++;
                                    }
                                }
                            }
                            Cursor=Cursors.Default; jb.Enabled=true;
                            MessageBox.Show("轉換完成，共 "+total+" 張 JPG，放在："+jpgSaveBox.Text);
                            UpdateStatus("PDF 轉 JPG 完成。");
                        }
                    }catch(Exception ex){ Cursor=Cursors.Default; jb.Enabled=true; MessageBox.Show("轉換失敗："+ex.Message,"PDF 工具",MessageBoxButtons.OK,MessageBoxIcon.Warning); }
                };
                tabPdf2Jpg.Controls.Add(jb);
            }


            // MP3 分割合併標籤頁
            ListBox mp3List = new ListBox();
            mp3List.Location = new Point(16,16); mp3List.Size = new Size(950,150);
            mp3List.Font = new Font("Microsoft JhengHei UI",14F);
            mp3List.AllowDrop = true;
            mp3List.DragEnter += delegate(object sender,DragEventArgs e){ if(e.Data.GetDataPresent(DataFormats.FileDrop)) e.Effect=DragDropEffects.Copy; };
            mp3List.DragDrop += delegate(object sender,DragEventArgs e){ foreach(string f in (string[])e.Data.GetData(DataFormats.FileDrop)) if(f.ToLower().EndsWith(".mp3") && !mp3List.Items.Contains(f)) mp3List.Items.Add(f); };
            tabMp3.Controls.Add(mp3List);

            PictureBox waveBox = new PictureBox();
            waveBox.Location = new Point(16,174); waveBox.Size = new Size(950,110);
            waveBox.BackColor = Color.White; waveBox.BorderStyle = BorderStyle.FixedSingle;
            tabMp3.Controls.Add(waveBox);
            Label playLabel = new Label();
            playLabel.Text = "點波形設定開始時間，Shift+點設定結束時間。";
            playLabel.Location = new Point(16,290); playLabel.Size = new Size(600,30);
            tabMp3.Controls.Add(playLabel);
            Label mp3Hint = new Label();
            mp3Hint.Text = "拖放 MP3 進來。分割：選一個檔案填開始/結束時間；合併：依清單順序合併全部。框架切割不重新編碼，音質不變。";
            mp3Hint.Location = new Point(16,530); mp3Hint.Size = new Size(950,30); mp3Hint.Visible=false; mp3Hint.Size = new Size(950,34);
            tabMp3.Controls.Add(mp3Hint);
            Label startLabel = new Label();
            startLabel.Text = "開始分割："; startLabel.Location = new Point(16,348); startLabel.Size = new Size(130,36);
            tabMp3.Controls.Add(startLabel);
            TextBox startBox = new TextBox();
            startBox.Text = "00:00:00.000"; startBox.Location = new Point(152,346); startBox.Size = new Size(180,38);
            startBox.BackColor = Color.FromArgb(242,244,247);
            tabMp3.Controls.Add(startBox);
            Label endLabel = new Label();
            endLabel.Text = "結束分割："; endLabel.Location = new Point(352,348); endLabel.Size = new Size(130,36);
            tabMp3.Controls.Add(endLabel);
            TextBox endBox = new TextBox();
            endBox.Text = "00:00:00.000"; endBox.Location = new Point(488,346); endBox.Size = new Size(180,38);
            endBox.BackColor = Color.FromArgb(242,244,247);
            tabMp3.Controls.Add(endBox);
            Label mp3SaveLabel = new Label();
            mp3SaveLabel.Text = "輸出："; mp3SaveLabel.Location = new Point(16,398); mp3SaveLabel.Size = new Size(80,36);
            tabMp3.Controls.Add(mp3SaveLabel);
            TextBox mp3SaveBox = new TextBox();
            mp3SaveBox.Text = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
            mp3SaveBox.Location = new Point(102,396); mp3SaveBox.Size = new Size(500,38);
            mp3SaveBox.BackColor = Color.FromArgb(242,244,247);
            tabMp3.Controls.Add(mp3SaveBox);
            Button mp3Browse = MakeGlassButton("瀏覽");
            mp3Browse.Location = new Point(616,392); mp3Browse.Size = new Size(100,46);
            mp3Browse.Click += delegate{ FolderBrowserDialog fd=new FolderBrowserDialog(); if(fd.ShowDialog()==DialogResult.OK) mp3SaveBox.Text=fd.SelectedPath; };
            tabMp3.Controls.Add(mp3Browse);

            Button btnPlay = MakeGlassButton("▶ 播放");
            btnPlay.Location = new Point(700,322); btnPlay.Size = new Size(110,46);
            tabMp3.Controls.Add(btnPlay);
            Button btnPause = MakeGlassButton("⏸ 暫停");
            btnPause.Location = new Point(820,322); btnPause.Size = new Size(110,46);
            tabMp3.Controls.Add(btnPause);
            Button btnStop = MakeGlassButton("⏹ 停止");
            btnStop.Location = new Point(940,322); btnStop.Size = new Size(110,46);
            tabMp3.Controls.Add(btnStop);
            Button btnWave = MakeGlassButton("顯示波形");
            btnWave.Location = new Point(730,392); btnWave.Size = new Size(140,46);
            tabMp3.Controls.Add(btnWave);
            double mp3Duration = 0;
            btnPlay.Click += delegate{
                if(mp3List.SelectedIndex<0){ MessageBox.Show("先選一個 MP3。"); return; }
                Mci("close mp3play"); Mci("open \""+mp3List.SelectedItem.ToString()+"\" type mpegvideo alias mp3play"); Mci("play mp3play");
            };
            btnPause.Click += delegate{ Mci("pause mp3play"); };
            btnStop.Click += delegate{ Mci("stop mp3play"); Mci("close mp3play"); };
            btnWave.Click += delegate{
                try{
                    if(mp3List.SelectedIndex<0){ MessageBox.Show("先選一個 MP3。"); return; }
                    string src=mp3List.SelectedItem.ToString();
                    List<Mp3Frame> frames=ReadMp3Frames(src);
                    if(frames.Count==0){ MessageBox.Show("讀不到 MP3 框架。"); return; }
                    mp3Duration=0; foreach(Mp3Frame fr in frames) mp3Duration+=fr.Seconds;
                    Bitmap bmp=new Bitmap(waveBox.Width,waveBox.Height);
                    using(Graphics g=Graphics.FromImage(bmp)){
                        g.Clear(Color.White);
                        using(Pen grid=new Pen(Color.FromArgb(230,230,230)))
                            for(int x=0;x<bmp.Width;x+=40) g.DrawLine(grid,x,0,x,bmp.Height);
                        int maxLen=1; foreach(Mp3Frame fr in frames) if(fr.Length>maxLen) maxLen=fr.Length;
                        using(Pen pen=new Pen(Color.FromArgb(70,130,200))){
                            for(int x=0;x<bmp.Width;x++){
                                int a=(int)((double)x/bmp.Width*frames.Count);
                                int b=Math.Max(a+1,(int)((double)(x+1)/bmp.Width*frames.Count));
                                int peak=0;
                                for(int k=a;k<b && k<frames.Count;k++) if(frames[k].Length>peak) peak=frames[k].Length;
                                int amp=(int)((double)peak/maxLen*(bmp.Height/2-4));
                                g.DrawLine(pen,x,bmp.Height/2-amp,x,bmp.Height/2+amp);
                            }
                        }
                    }
                    waveBox.Image=bmp;
                    UpdateStatus("波形完成，總長度 "+TimeSpan.FromSeconds(mp3Duration).ToString());
                }catch(Exception ex){ MessageBox.Show("波形失敗："+ex.Message); }
            };
            waveBox.MouseClick += delegate(object sender,MouseEventArgs e){
                if(mp3Duration<=0) return;
                double sec=mp3Duration*e.X/waveBox.Width;
                string t=TimeSpan.FromSeconds(sec).ToString(@"hh\:mm\:ss\.fff");
                if((Control.ModifierKeys & Keys.Shift)==Keys.Shift) endBox.Text=t; else startBox.Text=t;
            };
            string[] mp3btns = new string[]{"加入 MP3","清除","上移","下移","MP3 分割","MP3 合併"};
            for(int i=0;i<mp3btns.Length;i++){
                Button mb2 = MakeGlassButton(mp3btns[i]);
                mb2.Location = new Point(16+i*160,452); mb2.Size = new Size(150,54);
                int mi=i;
                mb2.Click += delegate{
                    try{
                        if(mi==0){
                            OpenFileDialog d=new OpenFileDialog(); d.Multiselect=true; d.Filter="MP3 檔案 (*.mp3)|*.mp3";
                            if(d.ShowDialog()==DialogResult.OK) foreach(string f in d.FileNames) if(!mp3List.Items.Contains(f)) mp3List.Items.Add(f);
                        }else if(mi==1) mp3List.Items.Clear();
                        else if(mi==2||mi==3){
                            int idx=mp3List.SelectedIndex; int j=idx+(mi==2?-1:1);
                            if(idx>=0&&j>=0&&j<mp3List.Items.Count){ object it=mp3List.Items[idx]; mp3List.Items.RemoveAt(idx); mp3List.Items.Insert(j,it); mp3List.SelectedIndex=j; }
                        }else{
                            if(!Directory.Exists(mp3SaveBox.Text)) Directory.CreateDirectory(mp3SaveBox.Text);
                            Cursor=Cursors.WaitCursor; mb2.Enabled=false;
                            if(mi==4){
                                if(mp3List.SelectedIndex<0){ MessageBox.Show("先選一個 MP3。"); Cursor=Cursors.Default; mb2.Enabled=true; return; }
                                string src=mp3List.SelectedItem.ToString();
                                string outPath=Path.Combine(mp3SaveBox.Text,Path.GetFileNameWithoutExtension(src)+"_分割.mp3");
                                Mp3Split(src,outPath,ParseTime(startBox.Text),ParseTime(endBox.Text));
                                MessageBox.Show("分割完成："+outPath);
                            }else{
                                if(mp3List.Items.Count<2){ MessageBox.Show("合併至少要 2 個 MP3。"); Cursor=Cursors.Default; mb2.Enabled=true; return; }
                                List<string> files=new List<string>();
                                foreach(object it in mp3List.Items) files.Add(it.ToString());
                                string outPath=Path.Combine(mp3SaveBox.Text,"MP3合併結果.mp3");
                                Mp3Merge(files,outPath);
                                MessageBox.Show("合併完成："+outPath);
                            }
                            Cursor=Cursors.Default; mb2.Enabled=true;
                        }
                    }catch(Exception ex){ Cursor=Cursors.Default; mb2.Enabled=true; MessageBox.Show("操作失敗："+ex.Message,"PDF 工具",MessageBoxButtons.OK,MessageBoxIcon.Warning); }
                };
                tabMp3.Controls.Add(mb2);
            }



            // 中英文切換選單
            ComboBox langBox = new ComboBox();
            langBox.Items.AddRange(new object[]{"中文","English"});
            langBox.SelectedIndex = 0;
            langBox.DropDownStyle = ComboBoxStyle.DropDownList;
            langBox.Location = new Point(1100,26); langBox.Size = new Size(140,36);
            langBox.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            langBox.Font = new Font("Microsoft JhengHei UI",13F);
            Controls.Add(langBox); langBox.BringToFront();
            Dictionary<string,string> zh2en = new Dictionary<string,string>{
                {"檔案清單","Files"},{"頁面編排（縮圖）","Pages (Thumbnails)"},{"壓縮","Compress"},{"PDF 轉 JPG","PDF to JPG"},{"MP3 分割合併","MP3 Split/Merge"},
                {"加入 PDF","Add PDF"},{"移除選取","Remove"},{"上移","Move Up"},{"下移","Move Down"},{"合併 PDF","Merge PDF"},{"Mix 混合","Mix"},{"分割單頁","Split Pages"},{"抽取頁碼","Extract Pages"},{"旋轉 90°","Rotate 90°"},{"清空清單","Clear List"},
                {"載入選取檔案頁面","Load Pages"},{"加入 PDF 頁面","Add PDF Pages"},{"刪除選取頁","Delete Page"},{"旋轉選取頁","Rotate Page"},{"頁面上移","Page Up"},{"頁面下移","Page Down"},{"輸出編排 PDF","Export PDF"},
                {"壓縮圖片","Compress Image"},{"壓縮影片","Compress Video"},{"壓縮 PDF 檔","Compress PDF"},{"添加文檔","Add Files"},{"添加資料夾","Add Folder"},{"清空列表","Clear List"},{"瀏覽","Browse"},
                {"添加 PDF","Add PDF"},{"轉成 JPG","Convert to JPG"},{"加入 MP3","Add MP3"},{"清除","Clear"},{"MP3 分割","Split MP3"},{"MP3 合併","Merge MP3"},
                {"拖放 PDF 到視窗即可加入；雙擊檔案開啟頁面編排。合併依清單順序，Mix 交錯穿插前兩個檔案。","Drop PDFs here to add; double-click a file to arrange pages. Merge follows list order; Mix interleaves the first two files."},{"抽取頁碼（例 1-3,5）：","Extract pages (e.g. 1-3,5):"},{"Mix 第二份倒序（背面掃描）","Mix: reverse 2nd file (back sides)"},{"拖拉縮圖調整順序；可刪除頁、旋轉單頁、加入其他 PDF 頁面，排好輸出新 PDF。","Drag thumbnails to reorder; delete, rotate, or insert pages, then export a new PDF."},{"拖放或點擊添加文檔（目前：壓縮 PDF 檔）","Drop or click to add files (current: Compress PDF)"},{"壓縮強度：","Compression strength:"},{"50% 中等質量","50% Medium quality"},{"輸出格式：","Output format:"},{"保持原格式","Keep original"},{"保存至：","Save to:"},{"原目錄","Original folder"},{"自訂","Custom"},{"拖放 PDF 進來，每一頁轉成一張 JPG，檔名為 原檔名_第N頁.jpg。","Drop PDFs here; each page becomes one JPG named file_pageN.jpg."},{"解析度 DPI：","Resolution DPI:"},{"輸出：","Output:"},{"拖放 MP3 進來。分割：選一個檔案填開始/結束時間；合併：依清單順序合併全部。框架切割不重新編碼，音質不變。","Drop MP3 files. Split: select one file and set start/end. Merge: join all in list order. Frame-cutting, no re-encode."},{"開始分割：","Split start:"},{"結束分割：","Split end:"},{"點波形設定開始時間，Shift+點設定結束時間。","Click waveform to set start, Shift+click to set end."},{"PDF 分割／合併工具","PDF Split / Merge Tool"},{"把 PDF 拖進來，或按「加入 PDF」開始。","Drop PDFs here, or click Add PDF to start."},{"▶ 播放","▶ Play"},{"⏸ 暫停","⏸ Pause"},{"⏹ 停止","⏹ Stop"},{"顯示波形","Waveform"}
            };
            Dictionary<Control,string> origText = new Dictionary<Control,string>();
            Action<Control> collect = null;
            collect = delegate(Control parent){
                foreach(Control c in parent.Controls){ if(c==langBox) continue; origText[c]=c.Text; collect(c); }
            };
            collect(this);
            langBox.SelectedIndexChanged += delegate{
                bool en = langBox.SelectedIndex==1;
                foreach(KeyValuePair<Control,string> kv in origText){
                    string t=kv.Value;
                    if(en && zh2en.ContainsKey(t)) kv.Key.Text=zh2en[t];
                    else kv.Key.Text=t;
                }
                Text = en ? "PDF Split / Merge Tool" : "PDF 分割／合併工具"; UpdateStatus(en ? "Drop PDFs here, or click Add PDF to start." : "把 PDF 拖進來，或按「加入 PDF」開始。");
            };

            statusLabel = new Label();
            statusLabel.Location = new Point(20,816); statusLabel.Size = new Size(1240,40);
            statusLabel.ForeColor = Color.FromArgb(0,90,160);
            Controls.Add(statusLabel);

            // 自動偵測調整：視窗大小改變時重新排版，清單高度跟著變，按鈕固定在底部不被蓋
            title.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            tabs.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            statusLabel.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            Dictionary<Control,int> designTop = new Dictionary<Control,int>();
            Dictionary<Control,int> designLeft = new Dictionary<Control,int>();
            Dictionary<Control,int> designWidth = new Dictionary<Control,int>();
            foreach(TabPage page in tabs.TabPages)
                foreach(Control c in page.Controls){ designTop[c] = c.Top; designLeft[c] = c.Left; designWidth[c] = c.Width; }
            int designPageHeight = 0; // 第一次排版時記錄實際高度
            EventHandler autoLayout = delegate{
                if(designPageHeight==0) designPageHeight = tabs.TabPages[0].ClientSize.Height;
                tabs.ItemSize = new Size(Math.Max(140,(tabs.Width-10)/5),44);
                foreach(TabPage page in tabs.TabPages){
                    int delta = page.ClientSize.Height - designPageHeight;
                    int offsetX = 0; // 排版校正：內容靠左，清單拉滿寬度
                    foreach(Control c in page.Controls){
                        c.Left = designLeft[c] + offsetX;
                        if(c == fileList || c == pageView || c == compressList || c == jpgList || c == mp3List){
                            c.Width = page.ClientSize.Width - c.Left - 16;
                            int reserved = c == fileList ? 254 : c == pageView ? 336 : c == jpgList ? 310 : c == mp3List ? 158 : 246; // 排版校正：清單下緣停在下方欄位上方
                            c.Height = Math.Max(80, reserved - 6 + delta);
                        }else if(c == waveBox){
                            c.Width = page.ClientSize.Width - c.Left - 16;
                            c.Top = designTop[c] + delta;
                        }else if(c.Left < 190 && c.Top < 300 && page == tabCompress){
                            // 左側模式按鈕固定左上
                        }else{
                            c.Top = designTop[c] + delta;
                        }
                    }
                }
            };
            fileList.SendToBack(); pageView.SendToBack(); compressList.SendToBack(); jpgList.SendToBack(); mp3List.SendToBack();
            // 拉視窗時減少閃爍：子控制項也開啟雙緩衝
            System.Reflection.PropertyInfo dbProp = typeof(Control).GetProperty("DoubleBuffered", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            if(dbProp != null){ dbProp.SetValue(tabs,true,null); foreach(TabPage pg in tabs.TabPages){ dbProp.SetValue(pg,true,null); foreach(Control cc in pg.Controls) dbProp.SetValue(cc,true,null); } }
            Resize += delegate{ SuspendLayout(); autoLayout(this,EventArgs.Empty); ResumeLayout(true); };
            Load += delegate{ autoLayout(this, EventArgs.Empty); }; // 只排一次
            UpdateStatus("把 PDF 拖進來，或按「加入 PDF」開始。");
        }

        private Button MakeGlassButton(string text)
        {
            Button b = new Button();
            b.Text = text; b.Font = new Font("Microsoft JhengHei UI",15F,FontStyle.Bold);
            b.ForeColor = Color.FromArgb(25,55,35);
            b.FlatStyle = FlatStyle.Flat; b.FlatAppearance.BorderSize = 0; b.BackColor = Color.Transparent;
            b.Paint += delegate(object s,PaintEventArgs e){
                Button btn=(Button)s; Rectangle r=new Rectangle(2,2,btn.Width-4,btn.Height-4);
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using(GraphicsPath path=new GraphicsPath()){
                    int rad=r.Height/2;
                    path.AddArc(r.X,r.Y,rad*2,r.Height,90,180);
                    path.AddArc(r.Right-rad*2,r.Y,rad*2,r.Height,270,180);
                    path.CloseFigure();
                    using(SolidBrush brush=new SolidBrush(Color.FromArgb(215,238,215))) e.Graphics.FillPath(brush,path);
                    using(Pen pen=new Pen(Color.FromArgb(140,175,145),1.5f)) e.Graphics.DrawPath(pen,path);
                    using(SolidBrush hi=new SolidBrush(Color.FromArgb(90,255,255,255)))
                        e.Graphics.FillEllipse(hi,new Rectangle(r.X+12,r.Y+4,r.Width-24,r.Height/2));
                }
                TextRenderer.DrawText(e.Graphics,btn.Text,btn.Font,btn.ClientRectangle,btn.ForeColor,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);
            };
            return b;
        }

        private bool IsEnglish(){ foreach(Control c in Controls){ ComboBox cb=c as ComboBox; if(cb!=null && cb.Items.Count==2 && cb.Items[1].ToString()=="English") return cb.SelectedIndex==1; } return false; }
        private void UpdateStatus(string msg){
            Dictionary<string,string> m = new Dictionary<string,string>{
                {"把 PDF 拖進來，或按「加入 PDF」開始。","Drop PDFs here, or click Add PDF to start."},
                {"已加入。","Added."},{"完成。","Done."},{"頁面編排已更新。","Page arrangement updated."},
                {"壓縮完成。","Compression done."},{"PDF 轉 JPG 完成。","PDF to JPG done."},
                {"壓縮處理中，請稍候，大檔案需要一些時間…","Compressing, please wait, large files take time..."}
            };
            if(IsEnglish()){
                if(m.ContainsKey(msg)) msg=m[msg];
                statusLabel.Text = msg + "  List: " + fileList.Items.Count + " PDF(s), arranged " + pages.Count + " page(s).";
            } else {
                statusLabel.Text = msg + "　清單 " + fileList.Items.Count + " 個 PDF，編排 " + pages.Count + " 頁。";
            }
        }
        private void AddFiles(string[] files){ foreach(string f in files) if(f.ToLower().EndsWith(".pdf") && !fileList.Items.Contains(f)) fileList.Items.Add(f); UpdateStatus("已加入。"); }

        private void OnButton(int idx)
        {
            try{
                if(idx==0){ OpenFileDialog d=new OpenFileDialog(); d.Filter="PDF 檔案 (*.pdf)|*.pdf"; d.Multiselect=true; if(d.ShowDialog()==DialogResult.OK) AddFiles(d.FileNames); }
                else if(idx==1){ if(fileList.SelectedIndex>=0) fileList.Items.RemoveAt(fileList.SelectedIndex); }
                else if(idx==2) MoveItem(-1);
                else if(idx==3) MoveItem(1);
                else if(idx==4) MergePdf();
                else if(idx==5) MixPdf();
                else if(idx==6) SplitPdf();
                else if(idx==7) ExtractPages();
                else if(idx==8) RotatePdf();
                else if(idx==9){ fileList.Items.Clear(); }
                UpdateStatus("完成。");
            }catch(Exception ex){ MessageBox.Show("操作失敗："+ex.Message,"PDF 工具",MessageBoxButtons.OK,MessageBoxIcon.Warning); }
        }

        private void MoveItem(int delta){
            int i=fileList.SelectedIndex, j=i+delta;
            if(i<0||j<0||j>=fileList.Items.Count) return;
            object item=fileList.Items[i]; fileList.Items.RemoveAt(i); fileList.Items.Insert(j,item); fileList.SelectedIndex=j;
        }
        private string SavePath(string name){ SaveFileDialog d=new SaveFileDialog(); d.Filter="PDF 檔案 (*.pdf)|*.pdf"; d.FileName=name; return d.ShowDialog()==DialogResult.OK?d.FileName:""; }

        private void MergePdf(){
            if(fileList.Items.Count<2){ MessageBox.Show("合併至少要加入 2 個 PDF。"); return; }
            string outPath=SavePath("合併結果.pdf"); if(outPath=="") return;
            using(PdfDocument output=new PdfDocument()){
                foreach(object item in fileList.Items)
                    using(PdfDocument input=PdfReader.Open(item.ToString(),PdfDocumentOpenMode.Import))
                        foreach(PdfPage page in input.Pages) output.AddPage(page);
                output.Save(outPath);
            }
            MessageBox.Show("合併完成："+outPath);
        }

        private void MixPdf(){
            if(fileList.Items.Count<2){ MessageBox.Show("Mix 需要清單前兩個 PDF：第一份正面、第二份背面。"); return; }
            string outPath=SavePath("Mix混合結果.pdf"); if(outPath=="") return;
            using(PdfDocument a=PdfReader.Open(fileList.Items[0].ToString(),PdfDocumentOpenMode.Import))
            using(PdfDocument b=PdfReader.Open(fileList.Items[1].ToString(),PdfDocumentOpenMode.Import))
            using(PdfDocument output=new PdfDocument()){
                int max=Math.Max(a.PageCount,b.PageCount);
                for(int i=0;i<max;i++){
                    if(i<a.PageCount) output.AddPage(a.Pages[i]);
                    int bi = mixReverse.Checked ? b.PageCount-1-i : i;
                    if(bi>=0 && bi<b.PageCount) output.AddPage(b.Pages[bi]);
                }
                output.Save(outPath);
            }
            MessageBox.Show("Mix 完成："+outPath);
        }

        private void SplitPdf(){
            if(fileList.Items.Count==0){ MessageBox.Show("先加入 PDF。"); return; }
            FolderBrowserDialog d=new FolderBrowserDialog(); d.Description="選擇分割後存放資料夾";
            if(d.ShowDialog()!=DialogResult.OK) return;
            int count=0;
            foreach(object item in fileList.Items){
                string name=Path.GetFileNameWithoutExtension(item.ToString());
                using(PdfDocument input=PdfReader.Open(item.ToString(),PdfDocumentOpenMode.Import))
                    for(int i=0;i<input.PageCount;i++)
                        using(PdfDocument output=new PdfDocument()){ output.AddPage(input.Pages[i]); output.Save(Path.Combine(d.SelectedPath,name+"_第"+(i+1)+"頁.pdf")); count++; }
            }
            MessageBox.Show("分割完成，共 "+count+" 頁，放在："+d.SelectedPath);
        }

        private List<int> ParseRange(string text,int maxPage){
            List<int> list=new List<int>();
            foreach(string part in text.Split(',')){
                string p=part.Trim(); if(p=="") continue;
                if(p.Contains("-")){ string[] ab=p.Split('-'); int a=int.Parse(ab[0].Trim()); int b=int.Parse(ab[1].Trim());
                    for(int i=a;i<=b;i++) if(i>=1&&i<=maxPage&&!list.Contains(i)) list.Add(i); }
                else { int i=int.Parse(p); if(i>=1&&i<=maxPage&&!list.Contains(i)) list.Add(i); }
            }
            return list;
        }

        private void ExtractPages(){
            if(fileList.SelectedIndex<0){ MessageBox.Show("先在清單選一個 PDF。"); return; }
            if(rangeBox.Text.Trim()==""){ MessageBox.Show("先輸入頁碼，例 1-3,5。"); return; }
            string src=fileList.SelectedItem.ToString();
            string outPath=SavePath(Path.GetFileNameWithoutExtension(src)+"_抽取.pdf"); if(outPath=="") return;
            using(PdfDocument input=PdfReader.Open(src,PdfDocumentOpenMode.Import))
            using(PdfDocument output=new PdfDocument()){
                foreach(int p in ParseRange(rangeBox.Text,input.PageCount)) output.AddPage(input.Pages[p-1]);
                if(output.PageCount==0){ MessageBox.Show("頁碼超出範圍，沒有抽取。"); return; }
                output.Save(outPath);
            }
            MessageBox.Show("抽取完成："+outPath);
        }

        private void RotatePdf(){
            if(fileList.SelectedIndex<0){ MessageBox.Show("先在清單選一個 PDF。"); return; }
            string src=fileList.SelectedItem.ToString();
            string outPath=SavePath(Path.GetFileNameWithoutExtension(src)+"_旋轉.pdf"); if(outPath=="") return;
            using(PdfDocument doc=PdfReader.Open(src,PdfDocumentOpenMode.Modify)){
                foreach(PdfPage page in doc.Pages) page.Rotate=(page.Rotate+90)%360;
                doc.Save(outPath);
            }
            MessageBox.Show("旋轉完成："+outPath);
        }




        [System.Runtime.InteropServices.DllImport("winmm.dll")]
        private static extern int mciSendString(string command, System.Text.StringBuilder buffer, int bufferSize, IntPtr hwndCallback);
        private void Mci(string command){ mciSendString(command,null,0,IntPtr.Zero); }
        private string FindFfmpeg(){
            foreach(string dir in new string[]{AppDomain.CurrentDomain.BaseDirectory,@"C:\ffmpeg\bin"}){
                string cand=Path.Combine(dir,"ffmpeg.exe");
                if(File.Exists(cand)) return cand;
            }
            return "";
        }

        private class Mp3Frame{ public int Offset; public int Length; public double Seconds; }
        private List<Mp3Frame> ReadMp3Frames(string path){
            byte[] data=File.ReadAllBytes(path);
            List<Mp3Frame> frames=new List<Mp3Frame>();
            int[] brV1=new int[]{0,32,40,48,56,64,80,96,112,128,160,192,224,256,320,0};
            int[] brV2=new int[]{0,8,16,24,32,40,48,56,64,80,96,112,128,144,160,0};
            int[] srV1=new int[]{44100,48000,32000,0};
            int[] srV2=new int[]{22050,24000,16000,0};
            int[] srV25=new int[]{11025,12000,8000,0};
            int i=0;
            if(data.Length>10 && data[0]==(byte)'I' && data[1]==(byte)'D' && data[2]==(byte)'3'){
                int size=((data[6]&0x7F)<<21)|((data[7]&0x7F)<<14)|((data[8]&0x7F)<<7)|(data[9]&0x7F);
                i=10+size;
            }
            while(i+4<data.Length){
                if(data[i]!=0xFF || (data[i+1]&0xE0)!=0xE0){ i++; continue; }
                int version=(data[i+1]>>3)&3;
                int layer=(data[i+1]>>1)&3;
                if(version==1 || layer!=1){ i++; continue; }
                int brIdx=(data[i+2]>>4)&15;
                int srIdx=(data[i+2]>>2)&3;
                int padding=(data[i+2]>>1)&1;
                if(brIdx==0||brIdx==15||srIdx==3){ i++; continue; }
                int bitrate=(version==3?brV1[brIdx]:brV2[brIdx])*1000;
                int sampleRate=version==3?srV1[srIdx]:version==2?srV2[srIdx]:srV25[srIdx];
                int samplesPerFrame=version==3?1152:576;
                int frameLen=(samplesPerFrame/8*bitrate/sampleRate)+padding;
                if(frameLen<=4 || i+frameLen>data.Length){ i++; continue; }
                Mp3Frame f=new Mp3Frame();
                f.Offset=i; f.Length=frameLen; f.Seconds=(double)samplesPerFrame/sampleRate;
                frames.Add(f);
                i+=frameLen;
            }
            return frames;
        }
        private void Mp3Split(string src,string outPath,double startSec,double endSec){
            List<Mp3Frame> frames=ReadMp3Frames(src);
            if(frames.Count==0) throw new Exception("讀不到 MP3 框架，檔案可能不是標準 MP3。");
            byte[] data=File.ReadAllBytes(src);
            double t=0;
            using(FileStream fs=new FileStream(outPath,FileMode.Create)){
                foreach(Mp3Frame f in frames){
                    if(t>=startSec && (endSec<=0 || t<endSec)) fs.Write(data,f.Offset,f.Length);
                    t+=f.Seconds;
                }
            }
        }
        private void Mp3Merge(List<string> files,string outPath){
            using(FileStream fs=new FileStream(outPath,FileMode.Create)){
                foreach(string src in files){
                    List<Mp3Frame> frames=ReadMp3Frames(src);
                    byte[] data=File.ReadAllBytes(src);
                    foreach(Mp3Frame f in frames) fs.Write(data,f.Offset,f.Length);
                }
            }
        }
        private double ParseTime(string text){
            TimeSpan ts;
            if(TimeSpan.TryParse(text,out ts)) return ts.TotalSeconds;
            return 0;
        }
        private void RunFfmpeg(string ffmpeg,string args){
            System.Diagnostics.ProcessStartInfo psi=new System.Diagnostics.ProcessStartInfo(ffmpeg,args);
            psi.UseShellExecute=false; psi.CreateNoWindow=true;
            using(System.Diagnostics.Process proc=System.Diagnostics.Process.Start(psi)){ proc.WaitForExit(); }
        }
        private void CompressImage(string src,string outPath,int quality){
            using(Image img=Image.FromFile(src)){
                System.Drawing.Imaging.ImageCodecInfo codec=null;
                foreach(System.Drawing.Imaging.ImageCodecInfo c in System.Drawing.Imaging.ImageCodecInfo.GetImageEncoders())
                    if(c.MimeType=="image/jpeg") codec=c;
                using(System.Drawing.Imaging.EncoderParameters ep=new System.Drawing.Imaging.EncoderParameters(1)){
                    ep.Param[0]=new System.Drawing.Imaging.EncoderParameter(System.Drawing.Imaging.Encoder.Quality,(long)quality);
                    using(Bitmap bmp=new Bitmap(img)) bmp.Save(outPath,codec,ep);
                }
            }
        }
        private void CompressVideo(string src,string outPath,int quality){
            string ffmpeg="";
            foreach(string dir in new string[]{AppDomain.CurrentDomain.BaseDirectory,@"C:\ffmpeg\bin"}){
                string cand=Path.Combine(dir,"ffmpeg.exe");
                if(File.Exists(cand)){ ffmpeg=cand; break; }
            }
            if(ffmpeg=="") throw new Exception("未偵測到 ffmpeg，影片壓縮需要 ffmpeg.exe 放在程式旁邊。");
            int crf = quality<=30 ? 32 : quality<=60 ? 26 : 20;
            System.Diagnostics.ProcessStartInfo psi=new System.Diagnostics.ProcessStartInfo(ffmpeg,
                "-y -i \""+src+"\" -vcodec libx264 -crf "+crf+" -acodec aac \""+outPath+"\"");
            psi.UseShellExecute=false; psi.CreateNoWindow=true;
            using(System.Diagnostics.Process proc=System.Diagnostics.Process.Start(psi)){ proc.WaitForExit(); }
        }
        private void CompressPdfFile(string src,string outPath,int quality){
            if(string.Equals(Path.GetFullPath(src),Path.GetFullPath(outPath),StringComparison.OrdinalIgnoreCase))
                throw new Exception("不能存成跟原檔同一個檔案。");
            string gs="";
            foreach(string cand in new string[]{"gswin32c.exe","gswin64c.exe"}){
                foreach(string dir in new string[]{AppDomain.CurrentDomain.BaseDirectory,@"C:\Program Files\gs",@"C:\Program Files (x86)\gs"}){
                    try{ if(Directory.Exists(dir)) foreach(string f in Directory.GetFiles(dir,cand,SearchOption.AllDirectories)){ gs=f; break; } }catch{}
                    if(gs!="") break;
                }
                if(gs!="") break;
            }
            if(gs!=""){
                string setting = quality<=30 ? "/screen" : quality<=60 ? "/ebook" : "/printer";
                System.Diagnostics.ProcessStartInfo psi=new System.Diagnostics.ProcessStartInfo(gs,
                    "-sDEVICE=pdfwrite -dCompatibilityLevel=1.5 -dPDFSETTINGS="+setting+" -dNOPAUSE -dQUIET -dBATCH -sOutputFile=\""+outPath+"\" \""+src+"\"");
                psi.UseShellExecute=false; psi.CreateNoWindow=true;
                using(System.Diagnostics.Process proc=System.Diagnostics.Process.Start(psi)){ proc.WaitForExit(); }
            }else{
                // 無 Ghostscript：逐頁渲染成 JPEG 重組，圖片真的變小，但文字變成圖片
                int dpi = quality<=30 ? 100 : quality<=60 ? 150 : 200;
                using(PdfiumViewer.PdfDocument doc=PdfiumViewer.PdfDocument.Load(src))
                using(PdfDocument output=new PdfDocument()){
                    for(int i=0;i<doc.PageCount;i++){
                        statusLabel.Text = "壓縮處理中：第 " + (i+1) + " / " + doc.PageCount + " 頁，請稍候…";
                        Application.DoEvents();
                        System.Drawing.SizeF pageSize=doc.PageSizes[i];
                        int w=(int)(pageSize.Width/72.0*dpi); int h=(int)(pageSize.Height/72.0*dpi);
                        using(Image img=doc.Render(i,w,h,dpi,dpi,false))
                        using(MemoryStream ms=new MemoryStream()){
                            System.Drawing.Imaging.ImageCodecInfo codec=null;
                            foreach(System.Drawing.Imaging.ImageCodecInfo c in System.Drawing.Imaging.ImageCodecInfo.GetImageEncoders())
                                if(c.MimeType=="image/jpeg") codec=c;
                            using(System.Drawing.Imaging.EncoderParameters ep=new System.Drawing.Imaging.EncoderParameters(1)){
                                ep.Param[0]=new System.Drawing.Imaging.EncoderParameter(System.Drawing.Imaging.Encoder.Quality,(long)quality);
                                using(Bitmap bmp=new Bitmap(img)) bmp.Save(ms,codec,ep);
                            }
                            ms.Position=0;
                            PdfPage page=output.AddPage();
                            page.Width=PdfSharp.Drawing.XUnit.FromPoint(pageSize.Width);
                            page.Height=PdfSharp.Drawing.XUnit.FromPoint(pageSize.Height);
                            using(PdfSharp.Drawing.XGraphics gfx=PdfSharp.Drawing.XGraphics.FromPdfPage(page))
                            using(PdfSharp.Drawing.XImage ximg=PdfSharp.Drawing.XImage.FromStream(ms))
                                gfx.DrawImage(ximg,0,0,page.Width,page.Height);
                        }
                    }
                    output.Save(outPath);
                }
            }
            if(File.Exists(outPath) && new FileInfo(outPath).Length>=new FileInfo(src).Length)
                File.Copy(src,outPath,true);
        }

        private void LoadPagesFromSelected(){
            if(fileList.SelectedIndex<0){ MessageBox.Show("先在檔案清單選一個 PDF。"); return; }
            pages.Clear(); AddPagesFromFile(fileList.SelectedItem.ToString()); RefreshPageView();
        }
        private void AddPagesFromFile(string path){
            using(PdfDocument input=PdfReader.Open(path,PdfDocumentOpenMode.Import))
                for(int i=0;i<input.PageCount;i++) pages.Add(new PageItem(path,i));
        }
        private Image RenderThumb(string path,int pageIndex){
            try{
                using(PdfiumViewer.PdfDocument doc=PdfiumViewer.PdfDocument.Load(path))
                    return doc.Render(pageIndex,150,200,96,96,false);
            }catch{
                Bitmap bmp=new Bitmap(150,200);
                using(Graphics g=Graphics.FromImage(bmp)){ g.Clear(Color.White); g.DrawRectangle(Pens.Gray,0,0,149,199);
                    g.DrawString("第"+(pageIndex+1)+"頁",new Font("Microsoft JhengHei UI",16F,FontStyle.Bold),Brushes.DarkBlue,new PointF(35,85)); }
                return bmp;
            }
        }
        private void RefreshPageView(){
            pageView.BeginUpdate(); pageView.Items.Clear(); thumbs.Images.Clear();
            for(int i=0;i<pages.Count;i++){
                thumbs.Images.Add(RenderThumb(pages[i].Source,pages[i].Page));
                ListViewItem item=new ListViewItem((i+1)+". "+Path.GetFileName(pages[i].Source)+" 第"+(pages[i].Page+1)+"頁"+(pages[i].Rotate!=0?" 旋轉"+pages[i].Rotate+"°":""));
                item.ImageIndex=i; pageView.Items.Add(item);
            }
            pageView.EndUpdate(); UpdateStatus("頁面編排已更新。");
        }
        private int SelectedPage(){ return pageView.SelectedIndices.Count>0?pageView.SelectedIndices[0]:-1; }

        private void OnPageButton(int idx)
        {
            try{
                if(idx==0) LoadPagesFromSelected();
                else if(idx==1){ OpenFileDialog d=new OpenFileDialog(); d.Filter="PDF 檔案 (*.pdf)|*.pdf"; d.Multiselect=true;
                    if(d.ShowDialog()==DialogResult.OK){ foreach(string f in d.FileNames){ AddFiles(new string[]{f}); AddPagesFromFile(f); } RefreshPageView(); } }
                else if(idx==2){ int i=SelectedPage(); if(i>=0){ pages.RemoveAt(i); RefreshPageView(); } }
                else if(idx==3){ int i=SelectedPage(); if(i>=0){ pages[i].Rotate=(pages[i].Rotate+90)%360; RefreshPageView(); pageView.Items[i].Selected=true; } }
                else if(idx==4||idx==5){ int i=SelectedPage(); int j=i+(idx==4?-1:1);
                    if(i>=0&&j>=0&&j<pages.Count){ PageItem t=pages[i]; pages[i]=pages[j]; pages[j]=t; RefreshPageView(); pageView.Items[j].Selected=true; } }
                else if(idx==6) ExportPages();
            }catch(Exception ex){ MessageBox.Show("操作失敗："+ex.Message,"PDF 工具",MessageBoxButtons.OK,MessageBoxIcon.Warning); }
        }

        private void ExportPages(){
            if(pages.Count==0){ MessageBox.Show("先載入頁面。"); return; }
            string outPath=SavePath("編排結果.pdf"); if(outPath=="") return;
            Dictionary<string,PdfDocument> cache=new Dictionary<string,PdfDocument>();
            try{
                using(PdfDocument output=new PdfDocument()){
                    foreach(PageItem p in pages){
                        if(!cache.ContainsKey(p.Source)) cache[p.Source]=PdfReader.Open(p.Source,PdfDocumentOpenMode.Import);
                        PdfPage page=output.AddPage(cache[p.Source].Pages[p.Page]);
                        if(p.Rotate!=0) page.Rotate=(page.Rotate+p.Rotate)%360;
                    }
                    output.Save(outPath);
                }
            }finally{ foreach(PdfDocument d in cache.Values) d.Dispose(); }
            MessageBox.Show("輸出完成："+outPath);
        }
    }

    public static class Program
    {
        [STAThread] public static void Main(){ Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false); Application.Run(new MainForm()); }
    }
}
