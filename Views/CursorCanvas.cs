using Microsoft.UI.Input;
using Microsoft.UI.Xaml.Controls;

namespace ZukaiPad.Views;

/// <summary>
/// 操作対象・モードに応じてシステムカーソルを切り替えるキャンバス。
/// </summary>
public sealed class CursorCanvas : Canvas
{
    private InputSystemCursorShape? _currentCursorShape;

    public void SetCursor(InputSystemCursorShape? shape)
    {
        if (_currentCursorShape == shape)
        {
            return;
        }

        _currentCursorShape = shape;
        ProtectedCursor = shape is InputSystemCursorShape cursorShape
            ? InputSystemCursor.Create(cursorShape)
            : null;
    }
}
