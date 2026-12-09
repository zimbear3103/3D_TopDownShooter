using UnityEngine;

public class SkyboxRotator : MonoBehaviour
{
    [Header("1. Hiệu ứng Mây trôi (Xoay Skybox)")]
    public float rotationSpeed = 2.0f;

    [Header("2. Danh sách Material Bầu trời (Phím 1, 2, 3, 4)")]
    public Material[] skyboxList;

    [Header("3. [Điểm 9-10] Đồng bộ Sương mù & Đèn Mặt trời")]
    public Light directionalLight;
    public Color[] fogColors = new Color[]
    {
        new Color(0.68f, 0.88f, 0.98f), // Phím 1: Ban ngày (Xanh lơ sáng)
        new Color(0.85f, 0.42f, 0.22f), // Phím 2: Hoàng hôn (Cam đỏ)
        new Color(0.08f, 0.14f, 0.28f), // Phím 3: Ban đêm (Xanh tím than)
        new Color(0.45f, 0.52f, 0.58f)  // Phím 4: Trời mưa (Xám lạnh)
    };
    public float[] lightIntensities = new float[] { 1.2f, 0.8f, 0.15f, 0.4f };

    private float currentRotation = 0f;

    void Update()
    {
        // --- YÊU CẦU 1: XOAY BẦU TRỜI ĐỂ MÂY TRÔI ---
        if (RenderSettings.skybox != null && RenderSettings.skybox.HasProperty("_Rotation"))
        {
            currentRotation += rotationSpeed * Time.deltaTime;
            if (currentRotation >= 360f) currentRotation -= 360f;
            RenderSettings.skybox.SetFloat("_Rotation", currentRotation);
        }

        // --- YÊU CẦU 2: BẤM PHÍM 1, 2, 3, 4 ĐỔI BẦU TRỜI ---
        if (Input.GetKeyDown(KeyCode.Alpha1)) ChangeSkybox(0);
        else if (Input.GetKeyDown(KeyCode.Alpha2)) ChangeSkybox(1);
        else if (Input.GetKeyDown(KeyCode.Alpha3)) ChangeSkybox(2);
        else if (Input.GetKeyDown(KeyCode.Alpha4)) ChangeSkybox(3);
    }

    public void ChangeSkybox(int index)
    {
        if (skyboxList == null || index < 0 || index >= skyboxList.Length || skyboxList[index] == null)
            return;

        RenderSettings.skybox = skyboxList[index];

        if (RenderSettings.fog && fogColors != null && index < fogColors.Length)
            RenderSettings.fogColor = fogColors[index];

        if (directionalLight != null)
        {
            if (lightIntensities != null && index < lightIntensities.Length)
                directionalLight.intensity = lightIntensities[index];
            if (fogColors != null && index < fogColors.Length)
                directionalLight.color = fogColors[index];
        }

        DynamicGI.UpdateEnvironment();
    }
}
