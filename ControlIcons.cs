using System.IO;
using Il2CppScheduleOne.DevUtilities;
using Il2CppScheduleOne.UI.Input;
using UnityEngine;
using UnityEngine.UI;

namespace UsePhoneMoving;

/// <summary>
/// WASD in the bottom left, under the game's Tab/Esc hints, and a mouse in the bottom right, above the Discard slot.
/// They sit on the game's own hint canvas, which is always 1920 units wide (divided by the UI scale setting), so they
/// scale with the hints and stay clear of the hotbar at every screen shape.
/// </summary>
internal sealed class ControlIcons
{
    private GameObject _root; // destroyed together with the game's canvas when the scene changes
    private GameObject _move, _look;

    public void Update(bool move, bool look)
    {
        if (_root == null && (!(move || look) || !Create())) return;
        if (_move.activeSelf != move) _move.SetActive(move);
        if (_look.activeSelf != look) _look.SetActive(look);
    }

    private bool Create()
    {
        if (!Singleton<InputPromptsManager>.InstanceExists) return false;
        var hints = Singleton<InputPromptsManager>.Instance._inputPromptsUI;
        if (hints == null || hints._canvas == null) return false;

        _root = new GameObject("UsePhoneMovingIcons");
        var area = _root.AddComponent<RectTransform>();
        area.SetParent(hints._canvas.transform, false);
        area.anchorMin = Vector2.zero;
        area.anchorMax = Vector2.one;
        area.offsetMin = area.offsetMax = Vector2.zero;

        _move = AddIcon("wasd.png", corner: new Vector2(0f, 0f), position: new Vector2(29f, 27f), size: new Vector2(80f, 52f));
        _look = AddIcon("mouse.png", corner: new Vector2(1f, 0f), position: new Vector2(-28f, 84f), size: new Vector2(28f, 42f));
        return true;
    }

    private GameObject AddIcon(string file, Vector2 corner, Vector2 position, Vector2 size)
    {
        using var stream = typeof(ControlIcons).Assembly.GetManifestResourceStream(file);
        using var bytes = new MemoryStream();
        stream.CopyTo(bytes);
        var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        ImageConversion.LoadImage(texture, bytes.ToArray());
        texture.wrapMode = TextureWrapMode.Clamp;

        var icon = new GameObject(file);
        icon.transform.SetParent(_root.transform, false);
        var image = icon.AddComponent<RawImage>();
        image.texture = texture;
        image.raycastTarget = false; // never blocks clicks
        var rect = image.rectTransform;
        rect.anchorMin = rect.anchorMax = rect.pivot = corner;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return icon;
    }
}
