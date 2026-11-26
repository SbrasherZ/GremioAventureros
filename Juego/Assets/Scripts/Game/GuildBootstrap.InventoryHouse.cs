using UnityEngine;

// Real-world exterior camera preview of the guild building shown on the Casa tab of the Boss's inventory window.
public partial class GuildBootstrap
{
    const int InventoryHouseWidth = 640;
    const int InventoryHouseHeight = 400;
    const int InventoryHouseDepth = 24;
    const float InventoryHouseFov = 58f;
    const float InventoryHouseFar = 1000f;
    const float InventoryHousePadding = 12f;
    const float InventoryHouseCaptionHeight = 26f;
    const float InventoryHouseCaptionGap = 8f;
    const float InventoryHouseBorderWidth = 1f;

    // Matches the '01_frente_desde_camino' viewpoint in Tests/PlayMode/ScreenshotTests.cs.
    static readonly Vector3 InventoryHouseCamPos = new Vector3(6f, 4.5f, -21f);
    static readonly Vector3 InventoryHouseCamLookAt = new Vector3(-0.5f, 2.5f, -1f);

    Camera inventoryHouseCam;
    RenderTexture inventoryHouseTex;

    void InventoryHouseOpen()
    {
        InventoryHouseDestroy();

        inventoryHouseTex = new RenderTexture(InventoryHouseWidth, InventoryHouseHeight, InventoryHouseDepth, RenderTextureFormat.ARGB32);
        inventoryHouseTex.Create();

        inventoryHouseCam = new GameObject("InventarioCasaCamara").AddComponent<Camera>();
        inventoryHouseCam.transform.SetPositionAndRotation(
            InventoryHouseCamPos,
            Quaternion.LookRotation(InventoryHouseCamLookAt - InventoryHouseCamPos));
        inventoryHouseCam.targetTexture = inventoryHouseTex;
        inventoryHouseCam.fieldOfView = InventoryHouseFov;
        inventoryHouseCam.farClipPlane = InventoryHouseFar;
        inventoryHouseCam.enabled = false;
    }

    void InventoryHouseClose()
    {
        InventoryHouseDestroy();
    }

    void InventoryHouseDestroy()
    {
        if (inventoryHouseCam != null)
        {
            inventoryHouseCam.enabled = false;
            inventoryHouseCam.targetTexture = null;
            Destroy(inventoryHouseCam.gameObject);
            inventoryHouseCam = null;
        }

        if (inventoryHouseTex != null)
        {
            inventoryHouseTex.Release();
            Destroy(inventoryHouseTex);
            inventoryHouseTex = null;
        }
    }

    void DrawInventoryHousePage(Rect rect)
    {
        float s = UiTheme.Scale;
        float pad = Mathf.Round(InventoryHousePadding * s);
        float captionH = Mathf.Round(InventoryHouseCaptionHeight * s);
        float gap = Mathf.Round(InventoryHouseCaptionGap * s);

        GUI.Box(rect, GUIContent.none, UiTheme.Window);

        float availW = Mathf.Max(0f, rect.width - pad * 2f);
        float availH = Mathf.Max(0f, rect.height - pad * 2f - captionH - gap);
        float aspect = (float)InventoryHouseWidth / InventoryHouseHeight;
        float drawW = availW;
        float drawH = drawW / aspect;
        if (drawH > availH)
        {
            drawH = availH;
            drawW = drawH * aspect;
        }

        float blockH = drawH + gap + captionH;
        float startY = rect.y + Mathf.Floor((rect.height - blockH) * 0.5f);
        var imageRect = new Rect(rect.x + Mathf.Floor((rect.width - drawW) * 0.5f), startY, drawW, drawH);

        if (inventoryHouseTex != null)
            GUI.DrawTexture(imageRect, inventoryHouseTex, ScaleMode.ScaleToFit);
        DrawRectOutline(imageRect, UiTheme.BorderColor, InventoryHouseBorderWidth);

        var captionRect = new Rect(rect.x + pad, imageRect.yMax + gap, availW, captionH);
        string houseTitle = string.IsNullOrWhiteSpace(guild?.Name) ? "Tu gremio" : guild.Name;
        GUI.Label(captionRect, houseTitle, inventoryCenteredHeadingStyle);
    }
}
