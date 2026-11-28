using UnityEngine;
using UnityEditor;
using System.Collections.Generic;

public class BatchAssetRenamer : EditorWindow
{
    // --- データ ---
    class RenameSlot
    {
        public Object obj;
        public string newName = "";
    }

    List<RenameSlot> slots = new List<RenameSlot>();
    Vector2 scrollPos;

    // --- ツール設定 ---
    bool showTools = true;
    string findStr = "";
    string replaceStr = "";
    string autoFillStr = "";
    enum AutoFillMode { Direct, Prefix, Suffix }
    AutoFillMode autoFillMode = AutoFillMode.Direct;

    // ================================================================
    [MenuItem("Tools/Mitsuki/Batch Asset Renamer")]
    static void Open()
    {
        GetWindow<BatchAssetRenamer>("Batch Renamer");
    }

    // ================================================================
    void OnEnable()
    {
        EnsureEmptySlot();
    }

    void OnGUI()
    {
        EditorGUILayout.LabelField("一括リネーム", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox(
            "プロジェクトやヒエラルキーからオブジェクトをドラッグ＆ドロップしてください。\n" +
            "変換先の名前を入力して「一括リネーム」ボタンを押すと名前が変更されます。",
            MessageType.Info);

        EditorGUILayout.Space(6);

        // ===== ツールセクション =====
        DrawToolsSection();

        EditorGUILayout.Space(4);

        scrollPos = EditorGUILayout.BeginScrollView(scrollPos);

        // ヘッダー
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField("オブジェクト", EditorStyles.miniLabel, GUILayout.MinWidth(120));
        EditorGUILayout.LabelField("元の名前", EditorStyles.miniLabel, GUILayout.Width(140));
        GUILayout.Space(22); // ←ボタン分
        EditorGUILayout.LabelField("→ 変換先の名前", EditorStyles.miniLabel, GUILayout.MinWidth(120));
        GUILayout.Space(22); // ×ボタン分
        EditorGUILayout.EndHorizontal();

        DrawSeparator();

        for (int i = 0; i < slots.Count; i++)
        {
            DrawSlot(i);
        }

        EditorGUILayout.EndScrollView();

        EditorGUILayout.Space(8);

        // ===== ボタン =====
        EditorGUILayout.BeginHorizontal();
        GUILayout.FlexibleSpace();

        GUI.enabled = HasAnyValidRename();
        if (GUILayout.Button("一括リネーム", GUILayout.Height(30), GUILayout.Width(200)))
        {
            ExecuteRename();
        }
        GUI.enabled = true;

        GUILayout.FlexibleSpace();
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.Space(4);

        // スロット状態を整理
        CleanUpSlots();
        EnsureEmptySlot();
    }

    // ================================================================
    // ツールセクション
    // ================================================================
    void DrawToolsSection()
    {
        showTools = EditorGUILayout.Foldout(showTools, "ツール", true, EditorStyles.foldoutHeader);
        if (!showTools) return;

        EditorGUI.indentLevel++;

        // ----- 元の名前を一括コピー -----
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField("元の名前を一括コピー", GUILayout.Width(160));
        if (GUILayout.Button("全スロットにコピー", GUILayout.Width(140)))
        {
            CopyAllOriginalNames();
        }
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.Space(4);

        // ----- 文字列置換 -----
        EditorGUILayout.LabelField("文字列の置換", EditorStyles.miniLabel);

        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField("検索", GUILayout.Width(40));
        findStr = EditorGUILayout.TextField(findStr);
        EditorGUILayout.LabelField("→", GUILayout.Width(20));
        EditorGUILayout.LabelField("置換", GUILayout.Width(40));
        replaceStr = EditorGUILayout.TextField(replaceStr);

        GUI.enabled = !string.IsNullOrEmpty(findStr);
        if (GUILayout.Button("置換", GUILayout.Width(50)))
        {
            FindAndReplace();
        }
        GUI.enabled = true;

        EditorGUILayout.EndHorizontal();

        EditorGUILayout.Space(4);

        // ----- 文字列の自動入力 -----
        EditorGUILayout.LabelField("文字列の自動入力", EditorStyles.miniLabel);

        EditorGUILayout.BeginHorizontal();
        autoFillMode = (AutoFillMode)EditorGUILayout.EnumPopup(autoFillMode, GUILayout.Width(80));
        autoFillStr = EditorGUILayout.TextField(autoFillStr);

        GUI.enabled = !string.IsNullOrEmpty(autoFillStr);
        if (GUILayout.Button("適用", GUILayout.Width(50)))
        {
            AutoFill();
        }
        GUI.enabled = true;

        EditorGUILayout.EndHorizontal();

        EditorGUI.indentLevel--;

        DrawSeparator();
    }

    // ================================================================
    // スロット描画
    // ================================================================
    void DrawSlot(int index)
    {
        var slot = slots[index];

        EditorGUILayout.BeginHorizontal();

        // Object フィールド (D&D 対応)
        EditorGUI.BeginChangeCheck();
        slot.obj = EditorGUILayout.ObjectField(
            slot.obj, typeof(Object), true, GUILayout.MinWidth(120));
        if (EditorGUI.EndChangeCheck())
        {
            // 新しくオブジェクトが入ったら newName をクリア
            slot.newName = "";
        }

        // 元の名前
        string originalName = slot.obj != null ? slot.obj.name : "—";
        EditorGUILayout.LabelField(originalName, GUILayout.Width(140));

        // 元の名前コピーボタン（個別）
        if (slot.obj != null)
        {
            if (GUILayout.Button("←", GUILayout.Width(20), GUILayout.Height(18)))
            {
                slot.newName = slot.obj.name;
            }
        }
        else
        {
            GUILayout.Space(22);
        }

        // 変換先の名前
        if (slot.obj != null)
        {
            slot.newName = EditorGUILayout.TextField(slot.newName, GUILayout.MinWidth(120));
        }
        else
        {
            EditorGUI.BeginDisabledGroup(true);
            EditorGUILayout.TextField("", GUILayout.MinWidth(120));
            EditorGUI.EndDisabledGroup();
        }

        // 削除ボタン
        if (slot.obj != null)
        {
            if (GUILayout.Button("×", GUILayout.Width(20), GUILayout.Height(18)))
            {
                slot.obj = null;
                slot.newName = "";
            }
        }
        else
        {
            GUILayout.Space(22);
        }

        EditorGUILayout.EndHorizontal();
    }

    // ================================================================
    // ツール機能
    // ================================================================

    /// <summary>全スロットの元の名前を変換先にコピーする</summary>
    void CopyAllOriginalNames()
    {
        foreach (var slot in slots)
        {
            if (slot.obj != null)
                slot.newName = slot.obj.name;
        }
    }

    /// <summary>全スロットの変換先名に対して文字列置換を行う</summary>
    void FindAndReplace()
    {
        if (string.IsNullOrEmpty(findStr)) return;

        foreach (var slot in slots)
        {
            if (slot.obj == null) continue;
            if (string.IsNullOrEmpty(slot.newName)) continue;

            slot.newName = slot.newName.Replace(findStr, replaceStr);
        }
    }

    /// <summary>全スロットの変換先名に文字列を自動入力する</summary>
    void AutoFill()
    {
        if (string.IsNullOrEmpty(autoFillStr)) return;

        foreach (var slot in slots)
        {
            if (slot.obj == null) continue;

            switch (autoFillMode)
            {
                case AutoFillMode.Direct:
                    slot.newName = autoFillStr;
                    break;
                case AutoFillMode.Prefix:
                    // 元の名前 or 既存の変換先名にプレフィックスを付ける
                    string baseName = string.IsNullOrEmpty(slot.newName) ? slot.obj.name : slot.newName;
                    slot.newName = autoFillStr + baseName;
                    break;
                case AutoFillMode.Suffix:
                    string baseNameS = string.IsNullOrEmpty(slot.newName) ? slot.obj.name : slot.newName;
                    slot.newName = baseNameS + autoFillStr;
                    break;
            }
        }
    }

    // ================================================================
    // リネーム実行
    // ================================================================
    void ExecuteRename()
    {
        int count = 0;

        Undo.IncrementCurrentGroup();
        int undoGroup = Undo.GetCurrentGroup();

        for (int i = 0; i < slots.Count; i++)
        {
            var slot = slots[i];
            if (slot.obj == null) continue;
            if (string.IsNullOrWhiteSpace(slot.newName)) continue;
            if (slot.newName == slot.obj.name) continue;

            string assetPath = AssetDatabase.GetAssetPath(slot.obj);

            if (!string.IsNullOrEmpty(assetPath))
            {
                // プロジェクトアセット（Prefab, AnimatorController 等）
                string error = AssetDatabase.RenameAsset(assetPath, slot.newName);
                if (string.IsNullOrEmpty(error))
                {
                    count++;
                    // 更新後のアセットを再取得
                    string dir = System.IO.Path.GetDirectoryName(assetPath);
                    string ext = System.IO.Path.GetExtension(assetPath);
                    string newPath = dir + "/" + slot.newName + ext;
                    slot.obj = AssetDatabase.LoadMainAssetAtPath(newPath);
                    slot.newName = "";
                }
                else
                {
                    Debug.LogWarning($"[BatchAssetRenamer] リネーム失敗: {slot.obj.name} → {slot.newName}\n{error}");
                }
            }
            else
            {
                // ヒエラルキー上の GameObject
                if (slot.obj is GameObject go)
                {
                    Undo.RecordObject(go, "Rename GameObject");
                    go.name = slot.newName;
                    slot.newName = "";
                    count++;
                }
                else
                {
                    Debug.LogWarning($"[BatchAssetRenamer] シーン内オブジェクトでないため名前変更できません: {slot.obj.name}");
                }
            }
        }

        Undo.SetCurrentGroupName("Batch Rename");
        Undo.CollapseUndoOperations(undoGroup);

        if (count > 0)
        {
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[BatchAssetRenamer] {count} 件のリネームが完了しました。");
        }
    }

    // ================================================================
    // ユーティリティ
    // ================================================================

    /// <summary>常に末尾に空きスロットが 1 つあるようにする</summary>
    void EnsureEmptySlot()
    {
        // 空きスロットがなければ追加
        bool hasEmpty = false;
        for (int i = slots.Count - 1; i >= 0; i--)
        {
            if (slots[i].obj == null)
            {
                hasEmpty = true;
                break;
            }
        }
        if (!hasEmpty || slots.Count == 0)
        {
            slots.Add(new RenameSlot());
        }
    }

    /// <summary>末尾の空きスロットが 2 つ以上あれば 1 つだけ残して削除</summary>
    void CleanUpSlots()
    {
        // 末尾から連続する空きスロットを数えて、1 つだけ残す
        int emptyTailCount = 0;
        for (int i = slots.Count - 1; i >= 0; i--)
        {
            if (slots[i].obj == null)
                emptyTailCount++;
            else
                break;
        }

        while (emptyTailCount > 1)
        {
            slots.RemoveAt(slots.Count - 1);
            emptyTailCount--;
        }
    }

    bool HasAnyValidRename()
    {
        for (int i = 0; i < slots.Count; i++)
        {
            var s = slots[i];
            if (s.obj != null && !string.IsNullOrWhiteSpace(s.newName) && s.newName != s.obj.name)
                return true;
        }
        return false;
    }

    void DrawSeparator()
    {
        Rect r = EditorGUILayout.GetControlRect(GUILayout.Height(1));
        EditorGUI.DrawRect(r, new Color(0.5f, 0.5f, 0.5f, 0.5f));
    }
}
