using System.Collections;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Rainbow.Playtest
{
    public partial class FirstPlay
    {
        enum Practice { None, Name, Baby, Cords }
        static Practice practice;

        bool ReadPracticeShortcut()
        {
            var keys = Keyboard.current;
            if (keys == null || !keys.shiftKey.isPressed) return false;
            if (keys.digit1Key.wasPressedThisFrame) practice = Practice.Name;
            else if (keys.digit2Key.wasPressedThisFrame) practice = Practice.Baby;
            else if (keys.digit3Key.wasPressedThisFrame) practice = Practice.Cords;
            else return false;
            SceneManager.LoadScene(gameObject.scene.path);
            return true;
        }

        IEnumerator StartPractice()
        {
            var entry = practice;
            practice = Practice.None;
            stage = Stage.Opening;
            yield return null;
            EnterFuneral();
            SetMonocle(true);
            hint.Show(true);
            if (shots) { ArtPractice(entry); yield break; }
            if (entry == Practice.Name)
            {
                funeralItemIndex = 0;
                stage = Stage.Check;
                inspect.OpenFuneral(funeral.ItemIds[0], monocleWorn);
                UpdateNamingGuide();
                yield break;
            }
            foreach (var id in funeral.ItemIds)
            {
                var choices = funeral.ChoicesFor(id);
                var choice = choices[++funeralItemIndex % choices.Length];
                var record = new PlacedOffering { choice = choice };
                offerings.Add(id, record);
                words.Name(id, choice.name);
                PlaceOffering(record, funeral.PlacedModel(choice.choiceId));
            }
            surface.downOffset = placementViewOffset;
            if (entry == Practice.Baby) PromptBabyCheck();
            else
            {
                LeaveShell(offerings["EggBaby"]);
                surface.SetDown(true);
                BeginTying();
            }
        }
    }
}
