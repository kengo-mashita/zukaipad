using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace ZukaiPad.Views;

/// <summary>
/// 有効時にハンドカーソルを表示するツールバー用ボタン。
/// </summary>
public sealed class CursorButton : Button
{
    public CursorButton()
    {
        IsEnabledChanged += OnIsEnabledChanged;
        UpdateCursor();
    }

    private void OnIsEnabledChanged(object sender, DependencyPropertyChangedEventArgs e) =>
        UpdateCursor();

    private void UpdateCursor() =>
        ProtectedCursor = IsEnabled
            ? InputSystemCursor.Create(InputSystemCursorShape.Hand)
            : null;
}
