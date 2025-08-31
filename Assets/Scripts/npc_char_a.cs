

using UnityEngine;

public class npc_char_a : MonoBehaviour
{
    public string npcName = "Trader";
    [TextArea(3, 5)]
    public string[] dialogueLines;

    public void StartDialogue()
    {
        //Debug.Log(npcName + ": " + dialogueLines[0]);
        // Later: send this to UI dialogue box
        Debug.Log("Hi");
    }
}
