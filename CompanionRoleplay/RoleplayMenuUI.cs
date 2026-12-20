using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CompanionRoleplay
{
    public class RoleplayMenuUI : MonoBehaviour
    {
        private GameObject _customPanel;
        private CharacterCustomization _targetCompanion;

        private Transform _followBtnTrans;
        private Text _followBtnText;

        private bool IsMenuOpen => _customPanel != null && _customPanel.activeSelf;

        private void Update()
        {
            if (IsMenuOpen)
            {
                Cursor.visible = true;
                Cursor.lockState = CursorLockMode.None;
            }

            if (Input.GetKeyDown(Plugin.InteractionKey.Value))
            {
                if (IsMenuOpen)
                {
                    CloseMenu();
                    return;
                }

                if (CarryManager.IsCarrying)
                {
                    CarryManager.Instance.StopCarry();
                    return;
                }

                CharacterCustomization nearest = FindNearestVisibleCompanion(Plugin.GrabDistance.Value);
                if (nearest != null)
                {
                    OpenMenu(nearest);
                }
            }
        }

        private void OpenMenu(CharacterCustomization companion)
        {
            if (Global.code == null || Global.code.uiCombat == null || Global.code.uiCombat.interactionOptionsPanel == null)
            {
                Plugin.Log.LogError("[RoleplayMenuUI] Global.code.uiCombat.interactionOptionsPanel недоступен!");
                return;
            }

            _targetCompanion = companion;

            if (_customPanel == null)
            {
                BuildNativePanel();
            }

            RefreshFollowButton();

            if (_customPanel != null)
            {
                _customPanel.SetActive(true);
                Cursor.visible = true;
                Cursor.lockState = CursorLockMode.None;
            }
        }

        private void RefreshFollowButton()
        {
            if (_followBtnTrans == null) return;

            Companion comp = _targetCompanion != null ? _targetCompanion.GetComponent<Companion>() : null;
            bool canFollow = comp != null && SomaticBridge.CanFollow(comp);

            _followBtnTrans.gameObject.SetActive(canFollow);

            if (canFollow && _followBtnText != null)
            {
                _followBtnText.text = SomaticBridge.IsFollowing(comp) ? "STOP FOLLOW" : "FOLLOW ME";
            }
        }

        private void CloseMenu()
        {
            if (_customPanel != null)
            {
                _customPanel.SetActive(false);
            }
            _targetCompanion = null;

            Cursor.visible = false;
            Cursor.lockState = CursorLockMode.Locked;
        }

        private void BuildNativePanel()
        {
            GameObject origPanel = Global.code.uiCombat.interactionOptionsPanel;
            _customPanel = Instantiate(origPanel, origPanel.transform.parent);
            _customPanel.name = "CompanionRoleplayOptionsPanel";

            List<Transform> children = new List<Transform>();
            for (int i = 0; i < _customPanel.transform.childCount; i++)
            {
                children.Add(_customPanel.transform.GetChild(i));
            }

            if (children.Count == 0) return;

            // 1. CARRY
            Transform carryBtnTrans = children[0];
            SetupOptionButton(carryBtnTrans, "CARRY", () =>
            {
                CharacterCustomization target = _targetCompanion;
                CloseMenu();
                if (target != null)
                {
                    Companion comp = target.GetComponent<Companion>();
                    if (comp != null)
                    {
                        SomaticBridge.StopFollowing(comp);
                    }
                    CarryManager.Instance.StartCarry(target);
                }
            });

            // 2. FOLLOW ME / STOP FOLLOW
            _followBtnTrans = children.Count > 1
                ? children[1]
                : Instantiate(carryBtnTrans, _customPanel.transform);

            _followBtnText = _followBtnTrans.GetComponentInChildren<Text>();

            SetupOptionButton(_followBtnTrans, "FOLLOW ME", () =>
            {
                CharacterCustomization target = _targetCompanion;
                CloseMenu();
                if (target != null)
                {
                    Companion comp = target.GetComponent<Companion>();
                    if (comp != null)
                    {
                        SomaticBridge.ToggleFollow(comp);
                    }
                }
            });

            // 3. CLOSE
            Transform closeBtnTrans = children.Count > 2
                ? children[2]
                : Instantiate(carryBtnTrans, _customPanel.transform);

            SetupOptionButton(closeBtnTrans, "CLOSE", CloseMenu);

            carryBtnTrans.SetAsFirstSibling();
            _followBtnTrans.SetSiblingIndex(1);
            closeBtnTrans.SetAsLastSibling();

            for (int i = 3; i < children.Count; i++)
            {
                Destroy(children[i].gameObject);
            }
        }

        private void SetupOptionButton(Transform btnTransform, string label, UnityEngine.Events.UnityAction onClickAction)
        {
            btnTransform.gameObject.SetActive(true);

            LocalizationText locText = btnTransform.GetComponentInChildren<LocalizationText>();
            if (locText != null)
            {
                locText.enabled = false;
            }

            Text txt = btnTransform.GetComponentInChildren<Text>();
            if (txt != null)
            {
                txt.text = label;
            }

            Button btn = btnTransform.GetComponent<Button>();
            if (btn != null)
            {
                for (int i = 0; i < btn.onClick.GetPersistentEventCount(); i++)
                {
                    btn.onClick.SetPersistentListenerState(i, UnityEngine.Events.UnityEventCallState.Off);
                }
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(onClickAction);
            }
        }

        private CharacterCustomization FindNearestVisibleCompanion(float maxDistance)
        {
            Camera cam = Camera.main;
            if (cam == null || Player.code == null)
                return null;

            Vector3 playerPos = Player.code.transform.position;
            CharacterCustomization bestTarget = null;
            float bestScore = float.MaxValue;

            foreach (var comp in FindObjectsOfType<Companion>())
            {
                if (comp == null || !comp.gameObject.activeInHierarchy)
                    continue;

                CharacterCustomization cc = comp.GetComponent<CharacterCustomization>();
                if (cc == null)
                    continue;

                Vector3 targetPos = cc.transform.position + Vector3.up * 1.2f;
                float dist = Vector3.Distance(playerPos, cc.transform.position);
                if (dist > maxDistance)
                    continue;

                Vector3 vp = cam.WorldToViewportPoint(targetPos);
                if (vp.z <= 0f || vp.x < 0.15f || vp.x > 0.85f || vp.y < 0.1f || vp.y > 0.9f)
                    continue;

                float centerOffset = Vector2.Distance(new Vector2(vp.x, vp.y), new Vector2(0.5f, 0.5f));
                float score = dist + centerOffset * 2.0f;

                if (score < bestScore)
                {
                    bestScore = score;
                    bestTarget = cc;
                }
            }

            return bestTarget;
        }
    }
}
