using UnityEngine;

// Draws the message box and the Reset button.
public class PCUserInterface : MonoBehaviour
{
    public bool showReset;

    // Text shown in the box at the bottom of the screen.
    private string info = "Move your phone to scan, then tap a surface.";

    public void ShowMessage(string message)
    {
        info = message;
    }

    // Show the explanation for the tapped part.
    public void ShowPart(string partName)
    {
        info = Describe(partName);
    }

    // Check whether a tap landed on the Reset button.
    public bool IsOnReset(Vector2 touchPosition)
    {
        // Screen touches start at the bottom, GUI starts at the top.
        Vector2 guiPosition = new Vector2(
            touchPosition.x, Screen.height - touchPosition.y);

        return showReset && ResetArea().Contains(guiPosition);
    }

    // Area of the Reset button, measured from the top left.
    Rect ResetArea()
    {
        return new Rect(Screen.width * 0.65f, Screen.height * 0.06f,
            Screen.width * 0.3f, Screen.height * 0.07f);
    }

    // Matches the part's object name to an explanation.
    string Describe(string partName)
    {
        string n = partName.ToLower();

        if (n.Contains("cpu") || n.Contains("processor"))
            return "CPU: carries out the computer's instructions.";
        if (n.Contains("gpu") || n.Contains("graphic"))
            return "Graphics card: creates the images on the screen.";
        if (n.Contains("ram") && !n.Contains("frame"))
            return "RAM: short-term memory for programs in use.";
        if (n.Contains("mother"))
            return "Motherboard: connects all the parts together.";
        if (n.Contains("psu") || n.Contains("power"))
            return "Power supply: provides power to each part.";
        if (n.Contains("fan") || n.Contains("cooler"))
            return "Cooling: removes heat from the parts.";
        if (n.Contains("ssd") || n.Contains("hdd") || n.Contains("drive"))
            return "Storage: keeps files when the PC is off.";
        if (n.Contains("case"))
            return "Case: holds and protects the parts.";

        return "Part: " + partName;
    }

    // Draws the information box and the Reset button.
    void OnGUI()
    {
        GUIStyle style = new GUIStyle(GUI.skin.box);
        style.fontSize = Screen.width / 24;
        style.wordWrap = true;
        style.alignment = TextAnchor.MiddleCenter;
        style.normal.textColor = Color.white;

        GUI.Box(new Rect(Screen.width * 0.05f, Screen.height * 0.78f,
            Screen.width * 0.9f, Screen.height * 0.15f), info, style);

        if (showReset)
            GUI.Box(ResetArea(), "Reset", style);
    }
}