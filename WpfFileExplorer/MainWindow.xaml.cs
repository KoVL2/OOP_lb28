using Microsoft.Win32;
using System;
using System.Collections.ObjectModel;
using System.IO;
using System.IO.Compression;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;


namespace WpfFileExplorer
{
    public partial class MainWindow : Window
    {
        public ObservableCollection<FileItem> Files { get; set; }
        private string _currentEditPath = "";

        public MainWindow()
        {
            InitializeComponent();
            Files = new ObservableCollection<FileItem>();
            lvFiles.ItemsSource = Files;
            LoadDrives();
        }

        public class FileItem
        {
            public string Name { get; set; }
            public string Path { get; set; }
            public string Type { get; set; }
            public string Size { get; set; }
            public string Modified { get; set; }
            public bool IsDirectory { get; set; }
        }

        //завантаження дисків
        private void LoadDrives()
        {
            tvDrives.Items.Clear();
            foreach (DriveInfo drive in DriveInfo.GetDrives())
            {
                TreeViewItem item = new TreeViewItem();
                item.Header = drive.Name;
                item.Tag = drive.Name;
                tvDrives.Items.Add(item);
                LoadDirectories(item);
            }
        }

        //завантаження вмісту папки/диска
        private void LoadDirectories(TreeViewItem parent)
        {
            string path = parent.Tag.ToString();
            parent.Items.Clear();

            try
            {
                foreach (string dir in Directory.GetDirectories(path))
                {
                    DirectoryInfo info = new DirectoryInfo(dir);
                    TreeViewItem item = new TreeViewItem();
                    item.Header = info.Name;
                    item.Tag = dir;
                    parent.Items.Add(item);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Помилка доступу: " + ex.Message);
            }
        }

        //вибір елемента в дереві
        private void tvDrives_SelectedItemChanged(object sender, RoutedPropertyChangedEventArgs<object> e)
        {
            if (tvDrives.SelectedItem is TreeViewItem selected)
            {
                string path = selected.Tag?.ToString();
                if (!string.IsNullOrEmpty(path) && Directory.Exists(path))
                {
                    txtPath.Text = path;
                    LoadFiles(path);
                    ShowDirectoryProperties(path);
                }
            }
        }

        //завантаження файлів у listview
        private void LoadFiles(string path)
        {
            Files.Clear();
            try
            {
                string filter = (cmbFilter.SelectedItem as ComboBoxItem)?.Content.ToString() ?? "*.*";

                foreach (string dir in Directory.GetDirectories(path))
                {
                    DirectoryInfo info = new DirectoryInfo(dir);
                    Files.Add(new FileItem
                    {
                        Name = info.Name,
                        Path = dir,
                        Type = "Папка",
                        Size = "",
                        Modified = info.LastWriteTime.ToString(),
                        IsDirectory = true
                    });
                }

                foreach (string file in Directory.GetFiles(path, filter))
                {
                    FileInfo info = new FileInfo(file);
                    Files.Add(new FileItem
                    {
                        Name = info.Name,
                        Path = file,
                        Type = info.Extension,
                        Size = FormatSize(info.Length),
                        Modified = info.LastWriteTime.ToString(),
                        IsDirectory = false
                    });
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Помилка: " + ex.Message);
            }
        }

        //властивості папки
        private void ShowDirectoryProperties(string path)
        {
            try
            {
                DirectoryInfo dir = new DirectoryInfo(path);
                tbProperties.Text =
                    $"Назва: {dir.Name}\n" +
                    $"Повний шлях: {dir.FullName}\n" +
                    $"Розмір: {FormatSize(GetDirectorySize(path))}\n" +
                    $"Створено: {dir.CreationTime}\n" +
                    $"Змінено: {dir.LastWriteTime}\n" +
                    $"Доступ: {dir.LastAccessTime}\n" +
                    $"Атрибути: {dir.Attributes}";
            }
            catch { }
        }

        //властивості файлу
        private void ShowFileProperties(string path)
        {
            try
            {
                FileInfo file = new FileInfo(path);
                tbProperties.Text =
                    $"Назва: {file.Name}\n" +
                    $"Повний шлях: {file.FullName}\n" +
                    $"Тип: {file.Extension}\n" +
                    $"Розмір: {FormatSize(file.Length)}\n" +
                    $"Створено: {file.CreationTime}\n" +
                    $"Змінено: {file.LastWriteTime}\n" +
                    $"Доступ: {file.LastAccessTime}\n" +
                    $"Атрибути: {file.Attributes}";
            }
            catch { }
        }

        //перегляд вмісту файлу
        private void ShowFileContent(string path)
        {
            string ext = Path.GetExtension(path).ToLower();
            if (ext == ".jpg" || ext == ".jpeg" || ext == ".png" || ext == ".bmp" || ext == ".gif")
            {
                try
                {
                    BitmapImage bitmap = new BitmapImage();
                    bitmap.BeginInit();
                    bitmap.UriSource = new Uri(path);
                    bitmap.CacheOption = BitmapCacheOption.OnLoad;
                    bitmap.EndInit();
                    imgPreview.Source = bitmap;
                }
                catch { imgPreview.Source = null; }
            }
            else if (ext == ".txt")
            {
                txtFileContent.Text = File.ReadAllText(path);
            }
            else
            {
                txtFileContent.Text = "(Файл не є текстовим або графічним)";
                imgPreview.Source = null;
            }
        }

        //вибір елемента в listview
        private void lvFiles_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (lvFiles.SelectedItem is FileItem selected)
            {
                txtPath.Text = selected.Path;
                if (selected.IsDirectory)
                {
                    LoadFiles(selected.Path);
                    ShowDirectoryProperties(selected.Path);
                }
                else
                {
                    ShowFileProperties(selected.Path);
                    ShowFileContent(selected.Path);
                }
            }
        }

        //подвійний клік для відкриття папки
        private void lvFiles_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (lvFiles.SelectedItem is FileItem selected && selected.IsDirectory)
            {
                LoadFiles(selected.Path);
                ShowDirectoryProperties(selected.Path);
            }
        }

        //кнопка вгору
        private void btnUp_Click(object sender, RoutedEventArgs e)
        {
            string path = txtPath.Text;

            if (string.IsNullOrEmpty(path)) return;

            try
            {
                string parentPath = null;

                if (Directory.Exists(path))
                {
                    DirectoryInfo dir = new DirectoryInfo(path);
                    if (dir.Parent != null)
                    {
                        parentPath = dir.Parent.FullName;
                    }
                    else
                    {
                        MessageBox.Show("Ви вже в корені диска", "Інформація", MessageBoxButton.OK, MessageBoxImage.Information);
                        return;
                    }
                }
                else if (File.Exists(path))
                {
                    parentPath = Path.GetDirectoryName(path);
                }

                if (!string.IsNullOrEmpty(parentPath) && Directory.Exists(parentPath))
                {
                    txtPath.Text = parentPath;
                    LoadFiles(parentPath);
                    ShowDirectoryProperties(parentPath);
                    SelectNodeByPath(tvDrives, parentPath);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Помилка: " + ex.Message);
            }
        }

        //вибір вузла за шляхом
        private bool SelectNodeByPath(ItemsControl parent, string path)
        {
            foreach (object item in parent.Items)
            {
                if (item is TreeViewItem node)
                {
                    string nodePath = node.Tag?.ToString();
                    if (nodePath == path)
                    {
                        node.IsSelected = true;
                        node.BringIntoView();
                        return true;
                    }
                    if (SelectNodeByPath(node, path))
                        return true;
                }
            }
            return false;
        }

        //кнопка оновити
        private void btnRefresh_Click(object sender, RoutedEventArgs e)
        {
            if (Directory.Exists(txtPath.Text))
            {
                LoadFiles(txtPath.Text);
                ShowDirectoryProperties(txtPath.Text);
            }
        }

        //фільтрація
        private void cmbFilter_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!string.IsNullOrEmpty(txtPath.Text) && Directory.Exists(txtPath.Text))
                LoadFiles(txtPath.Text);
        }

        //ввід шляху вручну
        private void txtPath_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
        {
            if (e.Key == System.Windows.Input.Key.Enter && Directory.Exists(txtPath.Text))
            {
                LoadFiles(txtPath.Text);
                ShowDirectoryProperties(txtPath.Text);
            }
        }

        //створення папки
        private void btnCreateFolder_Click(object sender, RoutedEventArgs e)
        {
            string currentPath = txtPath.Text;
            if (!Directory.Exists(currentPath))
            {
                MessageBox.Show("Виберіть папку для створення");
                return;
            }

            string newFolderName = Microsoft.VisualBasic.Interaction.InputBox(
                "Введіть назву нової папки:", "Створення папки", "Нова папка");

            if (!string.IsNullOrEmpty(newFolderName))
            {
                string newPath = System.IO.Path.Combine(currentPath, newFolderName);
                try
                {
                    Directory.CreateDirectory(newPath);
                    RefreshCurrentFolder();
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Помилка створення папки: " + ex.Message);
                }
            }
        }

        //створення файлу
        private void btnCreateFile_Click(object sender, RoutedEventArgs e)
        {
            string currentPath = txtPath.Text;
            if (!Directory.Exists(currentPath))
            {
                MessageBox.Show("Виберіть папку для створення");
                return;
            }

            string newFileName = Microsoft.VisualBasic.Interaction.InputBox(
                "Введіть назву нового файлу (з розширенням):", "Створення файлу", "Новий.txt");

            if (!string.IsNullOrEmpty(newFileName))
            {
                string newPath = System.IO.Path.Combine(currentPath, newFileName);
                try
                {
                    File.WriteAllText(newPath, "");
                    RefreshCurrentFolder();
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Помилка створення файлу: " + ex.Message);
                }
            }
        }

        //копіювання
        private void btnCopy_Click(object sender, RoutedEventArgs e)
        {
            if (lvFiles.SelectedItem is FileItem selected)
            {
                string destPath = Microsoft.VisualBasic.Interaction.InputBox(
                    "Введіть шлях для копіювання:", "Копіювання", txtPath.Text);

                if (!string.IsNullOrEmpty(destPath))
                {
                    try
                    {
                        string destFullPath = System.IO.Path.Combine(destPath, selected.Name);
                        if (selected.IsDirectory)
                        {
                            CopyDirectory(selected.Path, destFullPath);
                        }
                        else
                        {
                            File.Copy(selected.Path, destFullPath, true);
                        }
                        RefreshCurrentFolder();
                        MessageBox.Show("Копіювання завершено!");
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Помилка копіювання: " + ex.Message);
                    }
                }
            }
            else
            {
                MessageBox.Show("Виберіть файл або папку для копіювання");
            }
        }

        //переміщення
        private void btnMove_Click(object sender, RoutedEventArgs e)
        {
            if (lvFiles.SelectedItem is FileItem selected)
            {
                string destPath = Microsoft.VisualBasic.Interaction.InputBox(
                    "Введіть шлях для переміщення:", "Переміщення", txtPath.Text);

                if (!string.IsNullOrEmpty(destPath))
                {
                    try
                    {
                        string destFullPath = System.IO.Path.Combine(destPath, selected.Name);
                        if (selected.IsDirectory)
                        {
                            Directory.Move(selected.Path, destFullPath);
                        }
                        else
                        {
                            File.Move(selected.Path, destFullPath);
                        }
                        RefreshCurrentFolder();
                        MessageBox.Show("Переміщення завершено!");
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Помилка переміщення: " + ex.Message);
                    }
                }
            }
            else
            {
                MessageBox.Show("Виберіть файл або папку для переміщення");
            }
        }

        //видалення
        private void btnDelete_Click(object sender, RoutedEventArgs e)
        {
            if (lvFiles.SelectedItem is FileItem selected)
            {
                if (MessageBox.Show($"Видалити '{selected.Name}'?", "Підтвердження",
                    MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
                {
                    try
                    {
                        if (selected.IsDirectory)
                        {
                            Directory.Delete(selected.Path, true);
                        }
                        else
                        {
                            File.Delete(selected.Path);
                        }
                        RefreshCurrentFolder();
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Помилка видалення: " + ex.Message);
                    }
                }
            }
            else
            {
                MessageBox.Show("Виберіть файл або папку для видалення");
            }
        }

        //перейменування
        private void btnRename_Click(object sender, RoutedEventArgs e)
        {
            if (lvFiles.SelectedItem is FileItem selected)
            {
                string newName = Microsoft.VisualBasic.Interaction.InputBox(
                    "Введіть нову назву:", "Перейменування", selected.Name);

                if (!string.IsNullOrEmpty(newName) && newName != selected.Name)
                {
                    try
                    {
                        string newPath = System.IO.Path.Combine(
                            System.IO.Path.GetDirectoryName(selected.Path), newName);

                        if (selected.IsDirectory)
                        {
                            Directory.Move(selected.Path, newPath);
                        }
                        else
                        {
                            File.Move(selected.Path, newPath);
                        }
                        RefreshCurrentFolder();
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Помилка перейменування: " + ex.Message);
                    }
                }
            }
            else
            {
                MessageBox.Show("Виберіть файл або папку для перейменування");
            }
        }

        //редагування атрибутів
        private void btnEditAttributes_Click(object sender, RoutedEventArgs e)
        {
            if (lvFiles.SelectedItem is FileItem selected)
            {
                string currentAttrs = "";
                if (selected.IsDirectory)
                {
                    currentAttrs = new DirectoryInfo(selected.Path).Attributes.ToString();
                }
                else
                {
                    currentAttrs = new FileInfo(selected.Path).Attributes.ToString();
                }

                string newAttrs = Microsoft.VisualBasic.Interaction.InputBox(
                    "Введіть нові атрибути (ReadOnly, Hidden, Archive, System, Normal):\n" +
                    "Або комбінації через кому (наприклад: ReadOnly, Hidden)",
                    "Редагування атрибутів", currentAttrs);

                if (!string.IsNullOrEmpty(newAttrs))
                {
                    try
                    {
                        if (selected.IsDirectory)
                        {
                            DirectoryInfo dir = new DirectoryInfo(selected.Path);
                            dir.Attributes = ParseAttributes(newAttrs);
                        }
                        else
                        {
                            FileInfo file = new FileInfo(selected.Path);
                            file.Attributes = ParseAttributes(newAttrs);
                        }
                        RefreshCurrentFolder();
                        ShowFileProperties(selected.Path);
                        MessageBox.Show("Атрибути змінено!");
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Помилка зміни атрибутів: " + ex.Message);
                    }
                }
            }
            else
            {
                MessageBox.Show("Виберіть файл або папку для зміни атрибутів");
            }
        }

        //розбір атрибутів
        private FileAttributes ParseAttributes(string attrString)
        {
            FileAttributes attrs = FileAttributes.Normal;
            string[] parts = attrString.Split(',');
            foreach (string part in parts)
            {
                string p = part.Trim();
                if (p.Equals("ReadOnly", StringComparison.OrdinalIgnoreCase))
                    attrs |= FileAttributes.ReadOnly;
                else if (p.Equals("Hidden", StringComparison.OrdinalIgnoreCase))
                    attrs |= FileAttributes.Hidden;
                else if (p.Equals("Archive", StringComparison.OrdinalIgnoreCase))
                    attrs |= FileAttributes.Archive;
                else if (p.Equals("System", StringComparison.OrdinalIgnoreCase))
                    attrs |= FileAttributes.System;
                else if (p.Equals("Normal", StringComparison.OrdinalIgnoreCase))
                    attrs = FileAttributes.Normal;
            }
            return attrs;
        }

        //редагування текстових файлів
        private void btnEditText_Click(object sender, RoutedEventArgs e)
        {
            if (lvFiles.SelectedItem is FileItem selected && !selected.IsDirectory)
            {
                string ext = System.IO.Path.GetExtension(selected.Name).ToLower();
                if (ext == ".txt" || ext == ".xml" || ext == ".json" || ext == ".cs" || ext == ".html" || ext == ".css" || ext == ".js")
                {
                    _currentEditPath = selected.Path;
                    txtEditContent.Text = File.ReadAllText(selected.Path);
                    var tabControl = FindVisualChild<TabControl>(this);
                    if (tabControl != null) tabControl.SelectedIndex = 3;
                }
                else
                {
                    MessageBox.Show("Редагувати можна тільки текстові файли (.txt, .xml, .json, .cs, .html, .css, .js)");
                }
            }
            else
            {
                MessageBox.Show("Виберіть текстовий файл для редагування");
            }
        }

        //збереження тексту
        private void btnSaveText_Click(object sender, RoutedEventArgs e)
        {
            if (!string.IsNullOrEmpty(_currentEditPath))
            {
                try
                {
                    File.WriteAllText(_currentEditPath, txtEditContent.Text);
                    MessageBox.Show("Файл збережено!");
                    RefreshCurrentFolder();
                    ShowFileContent(_currentEditPath);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Помилка збереження: " + ex.Message);
                }
            }
        }

        //скасування редагування тексту
        private void btnCancelEdit_Click(object sender, RoutedEventArgs e)
        {
            txtEditContent.Text = "";
            _currentEditPath = "";
        }

        //архівація zip
        private void btnZip_Click(object sender, RoutedEventArgs e)
        {
            if (lvFiles.SelectedItem is FileItem selected)
            {
                SaveFileDialog sfd = new SaveFileDialog();
                sfd.Filter = "ZIP Archive|*.zip";
                sfd.FileName = selected.Name + ".zip";
                sfd.InitialDirectory = System.IO.Path.GetDirectoryName(selected.Path);

                if (sfd.ShowDialog() == true)
                {
                    try
                    {
                        if (selected.IsDirectory)
                        {
                            ZipFile.CreateFromDirectory(selected.Path, sfd.FileName);
                        }
                        else
                        {
                            using (var archive = ZipFile.Open(sfd.FileName, ZipArchiveMode.Create))
                            {
                                archive.CreateEntryFromFile(selected.Path, selected.Name);
                            }
                        }
                        MessageBox.Show("Архів створено!");
                        RefreshCurrentFolder();
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Помилка архівації: " + ex.Message);
                    }
                }
            }
            else
            {
                MessageBox.Show("Виберіть файл або папку для архівації");
            }
        }

        //розпакування zip
        private void btnUnzip_Click(object sender, RoutedEventArgs e)
        {
            if (lvFiles.SelectedItem is FileItem selected && !selected.IsDirectory)
            {
                string ext = System.IO.Path.GetExtension(selected.Name).ToLower();
                if (ext == ".zip")
                {
                    string destFolder = System.IO.Path.Combine(
                        System.IO.Path.GetDirectoryName(selected.Path),
                        System.IO.Path.GetFileNameWithoutExtension(selected.Name));

                    try
                    {
                        ZipFile.ExtractToDirectory(selected.Path, destFolder);
                        MessageBox.Show("Розпакування завершено!");
                        RefreshCurrentFolder();
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Помилка розпакування: " + ex.Message);
                    }
                }
                else
                {
                    MessageBox.Show("Виберіть ZIP-файл для розпакування");
                }
            }
            else
            {
                MessageBox.Show("Виберіть ZIP-файл для розпакування");
            }
        }

        //отримання розміру папки
        private long GetDirectorySize(string path)
        {
            long size = 0;
            try
            {
                foreach (string file in Directory.GetFiles(path))
                    size += new FileInfo(file).Length;
                foreach (string dir in Directory.GetDirectories(path))
                    size += GetDirectorySize(dir);
            }
            catch { }
            return size;
        }

        //форматування розміру
        private string FormatSize(long bytes)
        {
            if (bytes >= 1073741824)
                return $"{bytes / 1073741824.0:F2} ГБ";
            if (bytes >= 1048576)
                return $"{bytes / 1048576.0:F2} МБ";
            if (bytes >= 1024)
                return $"{bytes / 1024.0:F2} КБ";
            return $"{bytes} Б";
        }

        //копіювання папки
        private void CopyDirectory(string sourceDir, string destDir)
        {
            Directory.CreateDirectory(destDir);
            foreach (string file in Directory.GetFiles(sourceDir))
            {
                string destFile = System.IO.Path.Combine(destDir, System.IO.Path.GetFileName(file));
                File.Copy(file, destFile, true);
            }
            foreach (string dir in Directory.GetDirectories(sourceDir))
            {
                string destSubDir = System.IO.Path.Combine(destDir, System.IO.Path.GetFileName(dir));
                CopyDirectory(dir, destSubDir);
            }
        }

        //оновлення поточної папки
        private void RefreshCurrentFolder()
        {
            if (Directory.Exists(txtPath.Text))
            {
                LoadFiles(txtPath.Text);
                ShowDirectoryProperties(txtPath.Text);
                LoadDrives();
            }
        }

        //пошук візуального дочірнього елемента
        private T FindVisualChild<T>(DependencyObject parent) where T : DependencyObject
        {
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
            {
                var child = VisualTreeHelper.GetChild(parent, i);
                if (child is T result) return result;
                var descendant = FindVisualChild<T>(child);
                if (descendant != null) return descendant;
            }
            return null;
        }
    }
}