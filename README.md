# PDF 分割／合併工具

Windows 桌面工具（C# WinForms），在本機處理檔案，不上傳使用者文件。

## 功能
- PDF 合併、Mix 交錯穿插（含第二份倒序，背面掃描用）
- PDF 分割單頁、抽取頁碼（例 `1-3,5`）、旋轉
- 頁面編排：縮圖拖拉重排、刪頁、單頁旋轉、插入其他 PDF 頁面
- 壓縮：圖片／PDF（影片壓縮需自行放置 ffmpeg.exe，未隨附）
- PDF 轉 JPG（DPI 100/150/200/300）
- MP3 分割／合併：框架切割，不重新編碼，音質不變；含波形選取

## 使用
下載 Release 壓縮包，解壓後執行 `PDF分割合併工具.exe`。
`PdfSharp.dll`、`PdfiumViewer.dll`、`pdfium.dll` 必須與 exe 放在同一資料夾。
加密 PDF 無法處理。

## 從原始碼建置
以 SharpDevelop 或 Visual Studio 開啟 `PDF分割合併工具.sln`，平台 x86，.NET Framework 4.0，按 F5／建置。

## 隱私
This program will not transfer any information to other networked systems unless specifically requested by the user or the person installing or operating it.

## Code signing policy
見 [CODE_SIGNING_POLICY.md](CODE_SIGNING_POLICY.md)（申請通過前為草稿，尚未取得簽署）。

## 授權
待專案維護者選定 OSI 認可授權後補上 LICENSE 檔。第三方元件見 THIRD_PARTY_NOTICES.txt。
