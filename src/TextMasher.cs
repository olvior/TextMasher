using System.Reflection;
using MonoMod.RuntimeDetour;
using Modding;
using System;

namespace TextMasher;

public class TextMasher : Mod
{
    public override string GetVersion() => "1.0.0.0";

    private static FieldInfo hiddenField;
    private FieldInfo proxyFSMField;

    private FixedUpdateDialogueBox fixedUpdate;

    public override void Initialize() {
        hiddenField = typeof(DialogueBox).GetField("hidden", BindingFlags.NonPublic | BindingFlags.Instance);
        proxyFSMField = typeof(DialogueBox).GetField("proxyFSM", BindingFlags.NonPublic | BindingFlags.Instance);

        MethodInfo DialogueBoxStart = typeof(DialogueBox).GetMethod("Start", BindingFlags.NonPublic | BindingFlags.Instance);
        MethodInfo DialogueBoxSendEndEvent = typeof(DialogueBox).GetMethod("SendEndEvent", BindingFlags.NonPublic | BindingFlags.Instance);
        MethodInfo DialogueBoxShowPage = typeof(DialogueBox).GetMethod("ShowPage", BindingFlags.Public | BindingFlags.Instance);

        new Hook(DialogueBoxStart, OnDialogueBoxStart);
        new Hook(DialogueBoxShowPage, OnShowPage);
        new Hook(DialogueBoxSendEndEvent, OnSendEndEvent);
    }

    internal static bool IsActive(DialogueBox self, bool log = false) {
        HeroActions actions = GameManager.instance.inputHandler.inputActions;
        bool hidden = (bool)hiddenField.GetValue(self);
        bool actionsEval = (actions.attack.IsPressed || actions.jump.IsPressed || actions.cast.IsPressed);
        return !hidden && actionsEval;
    }

    private void OnDialogueBoxStart(Action<DialogueBox> orig, DialogueBox self) {
        orig(self);
        fixedUpdate = self.gameObject.AddComponent<FixedUpdateDialogueBox>();
    }

    private delegate void ShowPageOrig(DialogueBox self, int pageNum);
    private void OnShowPage(ShowPageOrig orig, DialogueBox self, int pageNum) {
        orig(self, pageNum);

        if (IsActive(self))
        {
            self.Invoke("SpeedupTypewriter", 1f / 30);
        }
    }

    private void OnSendEndEvent(Action<DialogueBox> orig, DialogueBox self) {
        orig(self);

        if (IsActive(self))
        {
            fixedUpdate.fsm = (PlayMakerFSM)proxyFSMField.GetValue(self);
            fixedUpdate.Invoke("ClosePage", 1f / 30);
        }
    }
}
