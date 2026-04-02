using System;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace WpfApp1
{
    public partial class MainWindow : Window
    {
        private const int MaxLength = 5;
        private bool _isUpdatingText;
        private bool _textBoxInitialized = false;

        public MainWindow()
        {
            InitializeComponent();
        }

        /// <summary>
        /// 初回編集モード開始時に内部 TextBox を取得してイベントを登録する
        /// </summary>
        private void XamComboEditor_EditModeStarted(object sender, RoutedEventArgs e)
        {
            if (_textBoxInitialized) return;

            var textBox = FindVisualChild<TextBox>(xamComboEditor);
            if (textBox == null) return;

            textBox.CharacterCasing = CharacterCasing.Upper; // 小文字→大文字自動変換
            textBox.MaxLength = MaxLength;                   // 最大文字数

            textBox.TextChanged += TextBox_TextChanged;      // 不正文字除去
            DataObject.AddPastingHandler(textBox, TextBox_Pasting); // ペースト制御

            _textBoxInitialized = true;
        }

        /// <summary>
        /// 許可する文字かどうかを判定する（半角アルファベットおよび数字）
        /// </summary>
        private static bool IsAllowedChar(char c)
        {
            return (c >= 'a' && c <= 'z')
                || (c >= 'A' && c <= 'Z')
                || (c >= '0' && c <= '9');
        }

        /// <summary>
        /// TextChanged: 不正な文字（スペース・記号等）を除去
        /// ※ 大文字変換・文字数制限は CharacterCasing / MaxLength が担うため不要
        /// </summary>
        private void TextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_isUpdatingText) return;
            if (!(sender is TextBox textBox)) return;

            string current = textBox.Text;
            string filtered = new string(current.Where(IsAllowedChar).ToArray());

            if (filtered != current)
            {
                _isUpdatingText = true;
                int caretIndex = textBox.CaretIndex;
                textBox.Text = filtered;
                textBox.CaretIndex = Math.Min(caretIndex, filtered.Length);
                _isUpdatingText = false;
            }
        }

        /// <summary>
        /// ペースト操作: 半角アルファベット・数字のみ抽出し大文字変換、最大文字数に収める
        /// </summary>
        private void TextBox_Pasting(object sender, DataObjectPastingEventArgs e)
        {
            if (!(sender is TextBox textBox))
            {
                e.CancelCommand();
                return;
            }

            if (!e.DataObject.GetDataPresent(DataFormats.UnicodeText, true))
            {
                e.CancelCommand();
                return;
            }

            string clipText = e.DataObject.GetData(DataFormats.UnicodeText) as string ?? string.Empty;
            string filtered = new string(clipText.Where(IsAllowedChar).ToArray()).ToUpper();

            if (string.IsNullOrEmpty(filtered))
            {
                e.CancelCommand();
                return;
            }

            // 現在のテキスト（選択範囲を除いた部分）と合わせて最大文字数に収める
            string currentText = textBox.Text;
            int selStart = textBox.SelectionStart;
            int selLength = textBox.SelectionLength;
            string baseText = currentText.Substring(0, selStart)
                            + currentText.Substring(selStart + selLength);

            int remaining = MaxLength - baseText.Length;
            if (remaining <= 0)
            {
                e.CancelCommand();
                return;
            }

            string toInsert = filtered.Substring(0, Math.Min(filtered.Length, remaining));

            DataObject newDataObject = new DataObject();
            newDataObject.SetData(DataFormats.UnicodeText, toInsert);
            e.DataObject = newDataObject;
        }

        /// <summary>
        /// VisualTree を再帰的に走査して指定型の子要素を探す
        /// </summary>
        private static T FindVisualChild<T>(DependencyObject parent) where T : DependencyObject
        {
            if (parent == null) return null;

            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
            {
                var child = VisualTreeHelper.GetChild(parent, i);
                if (child is T typedChild) return typedChild;

                var result = FindVisualChild<T>(child);
                if (result != null) return result;
            }

            return null;
        }
    }
}