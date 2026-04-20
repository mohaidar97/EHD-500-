using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

[System.Serializable]
public class ErrorBody
{
    public string code;
    public string message;
}

[System.Serializable]
public class ErrorResponseWrapper
{
    public ErrorBody error;
}

public class PortBackendBridge : MonoBehaviour
{
    public PortRaycaster portRaycaster;
    public string backendUrl = "http://192.168.1.174:8000/api/v1/port-status";
    public float timeoutSeconds = 3f;

    private int requestSequence = 0;
    [Header("Failure Validation")]
    [SerializeField] private bool useSwitchIdOverride = false;
    [SerializeField] private string switchIdOverride = "";

    [SerializeField] private bool sendEmptySwitchId = false;
    [SerializeField] private bool sendEmptyPortNumber = false;

    [SerializeField] private bool showPortInUiText = true;

    public PortSelectionRequest GetCurrentRequest()
    {
        if (portRaycaster == null)
            return null;

        return portRaycaster.GetCurrentPortSelectionRequest();
    }

    public void ApplyResponse(PortStatusResponse response)
    {
        if (portRaycaster == null)
            return;

        portRaycaster.ApplyPortStatusResponse(response);
    }

    public void ApplyMockUp()
    {
        if (portRaycaster == null)
            return;

        portRaycaster.ApplyMockStatusForCurrentPort("UP");
    }

    public void ApplyMockDown()
    {
        if (portRaycaster == null)
            return;

        portRaycaster.ApplyMockStatusForCurrentPort("DOWN");
    }

    public void ApplyMockUnknown()
    {
        if (portRaycaster == null)
            return;

        portRaycaster.ApplyMockStatusForCurrentPort("UNKNOWN");
    }

    public void RequestStatusForCurrentSelection()
    {
        Debug.Log("RequestStatusForCurrentSelection called");

        if (portRaycaster == null)
        {
            Debug.LogError("PortBackendBridge: portRaycaster is NULL");
            return;
        }

        PortSelectionRequest request = portRaycaster.GetCurrentPortSelectionRequest();

        if (request == null)
        {
            Debug.LogError("PortBackendBridge: request is NULL");
            return;
        }

        string selectedSwitchId = request.switchId;
        string selectedPortNumber = request.portNumber;

        string outgoingSwitchId = GetOutgoingSwitchId(request.switchId);
        string outgoingPortNumber = GetOutgoingPortNumber(request.portNumber);

        PortSelectionRequest outgoingRequest = new PortSelectionRequest
        {
            switchId = outgoingSwitchId,
            portNumber = outgoingPortNumber
        };

        Debug.Log(
            "Sending request -> selectedSwitchId: " + selectedSwitchId +
            ", selectedPortNumber: " + selectedPortNumber +
            ", outgoingSwitchId: " + outgoingRequest.switchId +
            ", outgoingPortNumber: " + outgoingRequest.portNumber +
            ", url: " + backendUrl
        );

        requestSequence++;
        int requestId = requestSequence;

        StartCoroutine(SendPortStatusRequest(
            outgoingRequest,
            requestId,
            selectedSwitchId,
            selectedPortNumber
        ));
    }

    private IEnumerator SendPortStatusRequest(
        PortSelectionRequest request,
        int requestId,
        string selectedSwitchId,
        string selectedPortNumber)

        {
        string requestJson = JsonUtility.ToJson(request);

        using (UnityWebRequest webRequest = new UnityWebRequest(backendUrl, "POST"))
        {
            byte[] bodyRaw = System.Text.Encoding.UTF8.GetBytes(requestJson);
            webRequest.uploadHandler = new UploadHandlerRaw(bodyRaw);
            webRequest.downloadHandler = new DownloadHandlerBuffer();
            webRequest.SetRequestHeader("Content-Type", "application/json");
            webRequest.timeout = Mathf.CeilToInt(timeoutSeconds);

            yield return webRequest.SendWebRequest();

            Debug.Log("Response received -> result: " + webRequest.result + ", code: " + webRequest.responseCode + ", body: " + webRequest.downloadHandler.text);

            if (requestId != requestSequence)
            {
                Debug.Log("Ignoring stale response because a newer request exists.");
                yield break;
            }

            if (webRequest.result == UnityWebRequest.Result.ConnectionError ||
                webRequest.result == UnityWebRequest.Result.DataProcessingError)
            {
                Debug.LogError("NO RESPONSE branch hit");
                portRaycaster.ApplyNoResponse(selectedSwitchId, selectedPortNumber);
                yield break;
            }

            if (webRequest.result == UnityWebRequest.Result.ProtocolError)
            {
                Debug.LogError("PROTOCOL ERROR branch hit");

                string errorText = webRequest.downloadHandler.text;
                ErrorResponseWrapper errorWrapper = null;

                if (!string.IsNullOrEmpty(errorText))
                {
                    errorWrapper = JsonUtility.FromJson<ErrorResponseWrapper>(errorText);
                }

                string message = "REQUEST FAILED";

                if (errorWrapper != null &&
                    errorWrapper.error != null &&
                    !string.IsNullOrEmpty(errorWrapper.error.message))
                {
                    message = "ERROR: " + errorWrapper.error.message;
                }

                portRaycaster.ApplyRequestError(selectedSwitchId, selectedPortNumber, message);
                yield break;
            }

            string json = webRequest.downloadHandler.text;

            if (string.IsNullOrEmpty(json))
            {
                Debug.LogError("Empty response body -> treating as NO RESPONSE");
                portRaycaster.ApplyNoResponse(selectedSwitchId, selectedPortNumber);
                yield break;
            }

            PortStatusResponse response = JsonUtility.FromJson<PortStatusResponse>(json);

            if (response == null)
            {
                Debug.LogError("Response JSON could not be parsed -> treating as NO RESPONSE");
                portRaycaster.ApplyNoResponse(selectedSwitchId, selectedPortNumber);
                yield break;
            }

            if (response.switchId != request.switchId || response.portNumber != request.portNumber)
            {
                Debug.LogWarning("Response does not match request. Ignoring.");
                yield break;
            }

            Debug.Log(
                "SUCCESS applying response -> backend switchId: " + response.switchId +
                ", backend portNumber: " + response.portNumber +
                ", status: " + response.status +
                ", selected switchId: " + selectedSwitchId +
                ", selected portNumber: " + selectedPortNumber
            );
            PortStatusResponse uiResponse = new PortStatusResponse
            {
                switchId = selectedSwitchId,
                portNumber = selectedPortNumber,
                status = response.status
            };

            portRaycaster.ApplyPortStatusResponse(uiResponse);
        }
    }
    private string GetOutgoingSwitchId(string originalSwitchId)
    {
        if (sendEmptySwitchId)
            return "";

        if (useSwitchIdOverride)
            return switchIdOverride ?? "";

        return originalSwitchId ?? "";
    }

    private string GetOutgoingPortNumber(string originalPortNumber)
    {
        if (sendEmptyPortNumber)
            return "";

        return originalPortNumber ?? "";
    }

    private string FormatUiText(string selectedPortNumber, string message)
    {
        if (!showPortInUiText)
            return message;

        string portLabel = string.IsNullOrWhiteSpace(selectedPortNumber)
            ? "Port ?"
            : $"Port {selectedPortNumber}";

        return $"{portLabel} — {message}";
    }
}