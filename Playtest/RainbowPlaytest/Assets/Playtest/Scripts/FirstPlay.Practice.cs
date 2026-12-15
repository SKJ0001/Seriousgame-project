using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using Art = Rainbow.Playtest.V3Art;

namespace Rainbow.Playtest
{
    public partial class FirstPlay
    {
        // 한 번의 씬 재시작에만 전달한다. 일반 재시작은 항상 제목으로 간다.
        static int practiceStart;
        bool ReadPracticeShortcut()
        {
            var keys = Keyboard.current;
            if (keys == null || !keys.shiftKey.isPressed) return false;
            for (int i = 0; i < 8; i++)
            {
                if (!keys[(Key)((int)Key.Digit1 + i)].wasPressedThisFrame) continue;
                practiceStart = i + 1;
                SceneManager.LoadScene(gameObject.scene.path);
                return true;
            }
            return false;
        }

        IEnumerator StartPractice()
        {
            int number = practiceStart;
            practiceStart = 0;
            stage = Stage.Opening;
            yield return null; // UI와 장면 구성 요소의 Start가 끝난 뒤 복원
            if (number == 1) { yield return Opening(); yield break; }
            if (title) title.gameObject.SetActive(false);
            audioSource.Play();
            right.enabled = turns.active = bag.keys = inspect.canSwap = true;
            words.SetEye(false);
            SeedItem("Lens", true);
            lensName = words.Word("Lens", false);
            hint.Set(false, lensName);
            hint.Show(true);
            SeedItem("BottleOld", number != 7);
            int completedGroups = Mathf.Min(number - 2, Groups.Length);
            for (int i = 0; i < completedGroups; i++)
                foreach (var id in Groups[i]) SeedItem(id, true);
            if (completedGroups > HandGroup)
            {
                book.Replace("WebbedHand", "WebbedHandGrown");
                StartCoroutine(LeakFromBox());
            }
            groupIndex = completedGroups - 1;
            if (number <= 6) NextGroup();
            else
            {
                inspect.LockRenaming();
                stage = Stage.Funeral;
                Guide(Art.TutorialWindow.Step.E2_CheckCorpse);
            }
        }

        void SeedItem(string id, bool correct)
        {
            var options = words.Candidates(id);
            if (options.Length > 0) words.Name(id, options[correct || options.Length < 2 ? 0 : 1]);
            book.Collect(id);
            Art.CorpseDress.I.Show(id, correct);
        }
    }
}
