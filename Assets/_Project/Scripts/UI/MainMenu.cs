using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.Collections;

namespace ReefBuilder
{
	public class MainMenu : MonoBehaviour {

		// The menu objects to toggle between
		public GameObject coralMenu;
		public GameObject miscMenu;
		public GameObject gameMenu;
		public GameObject gameMenuExpanded;
		public GameObject resourceMenu;

		// The toggle objects which switch between tabs
		public GameObject coralToggle;
		public GameObject miscToggle;

		public Color activeColor;
		public Color inactiveColor;

		private bool coralMenuVisible = true;
		private bool menuOpen = false;

	    private float originalAnchorMinY;
	    public float anchorMinYToRemoveWhenDisabled = 0.005f;

	    void Start () {
	        // The Menu scene's controller only starts and loads games; the in-game panels
	        // it would set up exist only in MainGame. (This used to throw and, with
	        // DontDestroyOnLoad, left an extra controller alive after every visit to the menu.)
	        if (coralToggle == null) {
	            return;
	        }

	        originalAnchorMinY = coralToggle.GetComponent<RectTransform>().anchorMin.y;

	        coralMenuVisible = !coralMenuVisible;
	        SwitchMenuMode(!coralMenuVisible);
		}

		public void NewGame(int game) {
	        // Record the slot before loading, or MainGame loads (and later saves over)
	        // whichever slot was used last.
	        PersistentSettings.Instance.SaveGameId = game;
			SceneManager.LoadScene ("MainGame");
		}

		public void LoadGame(int game) {
	        PersistentSettings.Instance.SaveGameId = game;
			SceneManager.LoadScene ("MainGame");
	    }

		public void SaveCurrentGame() {
			SaveLoad.Save (PersistentSettings.Instance.SaveGameId);
		}

		public void SaveAndExit() {
			SaveLoad.Save (PersistentSettings.Instance.SaveGameId);
			SceneManager.LoadScene ("Menu");
		}

		public void ReturnToMenu() {
			SceneManager.LoadScene ("Menu");
		}

		public void ExitGame() {
			Application.Quit();
		}

		public void DisplayGame() {
			gameMenuExpanded.SetActive (false);
			gameMenu.SetActive (true);
			resourceMenu.SetActive (true);
			menuOpen = false;
		}

		public void DisplayMenu() {
			gameMenuExpanded.SetActive (true);
			gameMenu.SetActive (false);
			resourceMenu.SetActive (false);
			menuOpen = true;
		}

		public void ToggleGameMenu() {
			// The menu is currently open, so should be closed!
			if (menuOpen) {
				DisplayGame ();
			} else {
				DisplayMenu ();
			}

		}

		public void SwitchMenuMode(bool coralMenuVisible) {

	        if(coralMenuVisible == this.coralMenuVisible)
	        {
	            return;
	        }

			this.coralMenuVisible = coralMenuVisible;

	        RectTransform enabledPanel = null;
	        RectTransform disabledPanel = null;

	        if (coralMenuVisible) {
				coralMenu.SetActive (true);
				miscMenu.SetActive (false);

				coralToggle.GetComponent<Image>().color = activeColor;
				miscToggle.GetComponent<Image>().color = inactiveColor;

	            enabledPanel = coralToggle.GetComponent<RectTransform>();
	            disabledPanel = miscToggle.GetComponent<RectTransform>();
	        } else {
				coralMenu.SetActive (false);
				miscMenu.SetActive (true);

				coralToggle.GetComponent<Image> ().color = inactiveColor;
				miscToggle.GetComponent<Image> ().color = activeColor;

	            enabledPanel = miscToggle.GetComponent<RectTransform>();
	            disabledPanel = coralToggle.GetComponent<RectTransform>();
	        }

	        enabledPanel.anchorMin = new Vector2(enabledPanel.anchorMin.x, originalAnchorMinY);
	        disabledPanel.anchorMin = new Vector2(disabledPanel.anchorMin.x, originalAnchorMinY + anchorMinYToRemoveWhenDisabled);
	    }
	}
}
