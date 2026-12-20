using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace CompanionRoleplay
{
    public class RoleplayMenuUI : MonoBehaviour
    {
        public static bool IsChoosingCallCompanion { get; private set; }

        private GameObject _customPanel;
        private CharacterCustomization _targetCompanion;

        private Transform _carryBtnTrans;
        private Transform _followBtnTrans;
        private Text _followBtnText;
        private Transform _callBtnTrans;

        private bool IsMenuOpen => _customPanel != null && _customPanel.activeSelf;

        private void Update()
        {
            if (IsChoosingCallCompanion && (Global.code == null || Global.code.uiChooseCompanion == null || !Global.code.uiChooseCompanion.gameObject.activeInHierarchy))
            {
                IsChoosingCallCompanion = false;
            }

            if (IsMenuOpen)
            {
                Cursor.visible = true;
                Cursor.lockState = CursorLockMode.None;
            }

            if (Input.GetKeyDown(Plugin.InteractionKey.Value))
            {
                if (IsChoosingCallCompanion)
                {
                    CancelCallChooser();
                    return;
                }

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
                bool canCallAnyone = SomaticBridge.HasAnyCallableCompanion();

                if (nearest != null || canCallAnyone)
                {
                    OpenMenu(nearest);
                }
            }
        }

        private void OpenMenu(CharacterCustomization companion)
        {
            if (Global.code == null || Global.code.uiCombat == null || Global.code.uiCombat.interactionOptionsPanel == null)
            {
                Plugin.Log.LogError("[RoleplayMenuUI] Global.code.uiCombat.interactionOptionsPanel is unavailable!");
                return;
            }

            _targetCompanion = companion;

            if (_customPanel == null)
            {
                BuildNativePanel();
            }

            RefreshButtonsVisibility();

            if (_customPanel != null)
            {
                _customPanel.SetActive(true);
                Cursor.visible = true;
                Cursor.lockState = CursorLockMode.None;
            }
        }

        private void RefreshButtonsVisibility()
        {
            Companion comp = _targetCompanion != null ? _targetCompanion.GetComponent<Companion>() : null;

            // 1. CARRY — только если рядом есть целевая компаньонка
            if (_carryBtnTrans != null)
            {
                _carryBtnTrans.gameObject.SetActive(_targetCompanion != null);
            }

            // 2. FOLLOW ME / STOP FOLLOW — только если рядом есть свободная целевая компаньонка
            if (_followBtnTrans != null)
            {
                bool canFollow = comp != null && SomaticBridge.CanFollow(comp);
                _followBtnTrans.gameObject.SetActive(canFollow);

                if (canFollow && _followBtnText != null)
                {
                    _followBtnText.text = SomaticBridge.IsFollowing(comp) ? "STOP FOLLOW" : "FOLLOW ME";
                }
            }

            // 3. CALL — всегда, если есть хоть одна доступная для вызова компаньонка
            if (_callBtnTrans != null)
            {
                _callBtnTrans.gameObject.SetActive(SomaticBridge.HasAnyCallableCompanion());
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

        private void OpenCallChooser()
        {
            CloseMenu();

            if (Global.code == null || Global.code.uiChooseCompanion == null)
            {
                Plugin.Log.LogError("[RoleplayMenuUI] Global.code.uiChooseCompanion is unavailable!");
                return;
            }

            var chooser = Global.code.uiChooseCompanion;
            IsChoosingCallCompanion = true;

            if (chooser.iconHolderSelectionPanel != null && chooser.iconHolderSelectionPanel.parent != null)
            {
                chooser.iconHolderSelectionPanel.parent.gameObject.SetActive(true);
            }

            if (chooser.txtNoAvailable != null)
            {
                chooser.txtNoAvailable.text = "";
            }

            for (int i = chooser.iconHolderSelectionPanel.childCount - 1; i >= 0; i--)
            {
                Destroy(chooser.iconHolderSelectionPanel.GetChild(i).gameObject);
            }

            if (Global.code.companions != null && Global.code.companions.items != null)
            {
                for (int i = 0; i < Global.code.companions.items.Count; i++)
                {
                    Transform unit = Global.code.companions.items[i];
                    if (unit == null) continue;

                    Companion comp = unit.GetComponent<Companion>();
                    if (comp == null || !SomaticBridge.CanCall(comp))
                        continue;

                    Transform iconTrans = Instantiate(chooser.iconPrefab);
                    iconTrans.SetParent(chooser.iconHolderSelectionPanel, false);
                    iconTrans.localScale = Vector3.one;

                    CompanionSelectionIcon icon = iconTrans.GetComponent<CompanionSelectionIcon>();
                    if (icon != null)
                    {
                        icon.Initiate(unit, true);
                    }

                    Button btn = iconTrans.GetComponentInChildren<Button>();
                    if (btn != null)
                    {
                        for (int p = 0; p < btn.onClick.GetPersistentEventCount(); p++)
                        {
                            btn.onClick.SetPersistentListenerState(p, UnityEngine.Events.UnityEventCallState.Off);
                        }
                        btn.onClick.RemoveAllListeners();

                        Companion targetComp = comp;
                        btn.onClick.AddListener(() =>
                        {
                            CancelCallChooser();
                            if (RM.code != null && RM.code.sndSelectCompanion != null)
                            {
                                RM.code.PlayOneShot(RM.code.sndSelectCompanion);
                            }
                            SomaticBridge.CallCompanion(targetComp);
                        });
                    }
                }
            }

            chooser.gameObject.SetActive(true);
            Global.code.onGUI = true;
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
        }

        private static void CancelCallChooser()
        {
            IsChoosingCallCompanion = false;
            if (Global.code != null && Global.code.uiChooseCompanion != null)
            {
                Global.code.uiChooseCompanion.Close();
            }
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
            _carryBtnTrans = children[0];
            SetupOptionButton(_carryBtnTrans, "CARRY", () =>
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
                : Instantiate(_carryBtnTrans, _customPanel.transform);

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

            // 3. CALL
            _callBtnTrans = children.Count > 2
                ? children[2]
                : Instantiate(_carryBtnTrans, _customPanel.transform);

            SetupOptionButton(_callBtnTrans, "CALL", OpenCallChooser);

            // 4. CLOSE
            Transform closeBtnTrans = children.Count > 3
                ? children[3]
                : Instantiate(_carryBtnTrans, _customPanel.transform);

            SetupOptionButton(closeBtnTrans, "CLOSE", CloseMenu);

            // Order top to bottom: CARRY -> FOLLOW -> CALL -> CLOSE
            _carryBtnTrans.SetAsFirstSibling();
            _followBtnTrans.SetSiblingIndex(1);
            _callBtnTrans.SetSiblingIndex(2);
            closeBtnTrans.SetAsLastSibling();

            for (int i = 4; i < children.Count; i++)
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
