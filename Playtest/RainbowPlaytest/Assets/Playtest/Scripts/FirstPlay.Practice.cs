using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Rainbow.Playtest
{
    public partial class FirstPlay
    {
        static bool practiceNaming;

        bool ReadPracticeShortcut()
        {
            var keys = Keyboard.current;
            if (keys == null || !keys.shiftKey.isPressed || !keys.digit1Key.wasPressedThisFrame) return false;
            practiceNaming = true;
            SceneManager.LoadScene(gameObject.scene.path);
            return true;
        }

        IEnumerator StartPractice()
        {
            practiceNaming = false;
            stage = Stage.Opening;
            yield return null;
            EnterFuneral();
            SetMonocle(true);
            hint.Show(true);
            funeralItemIndex = 0;
            stage = Stage.Check;
            inspect.OpenFuneral(funeral.ItemIds[0], monocleWorn);
            UpdateNamingGuide();
        }
    }
}
