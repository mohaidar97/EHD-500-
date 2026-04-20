using UnityEngine;
using TMPro;
using UnityEngine.UI;


[System.Serializable]
public class PortSelectionRequest
{
    public string switchId;
    public string portNumber;
}

[System.Serializable]
public class PortStatusResponse
{
    public string switchId;
    public string portNumber;
    public string status;
}


public class PortRaycaster : MonoBehaviour
{
    public Camera arCamera;
    public TextMeshProUGUI portText;
    public Image centerDot;
    public float maxDistance = 2f;
    private string currentSelectedPortName = null;
    private string currentSelectedPortNumber = null;
    private string currentSelectedSwitchId = null;
    private PortStatusResponse currentPortStatusResponse = null;
    private string lastHandledPortNumber = null;
    private string lastHandledSwitchId = null;
    public PortBackendBridge backendBridge;
    private string currentRequestStateText = null;
    private bool currentStatusIsSuccess = false;

    void Update()
    {
        Ray ray = arCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        RaycastHit hit;

        if (Physics.Raycast(ray, out hit, maxDistance))
        {
            PortTarget port = hit.collider.GetComponent<PortTarget>();

            if (port != null)
            {
                currentSelectedPortName = port.portName;
                currentSelectedPortNumber = ExtractPortNumber(port.portName);

                bool selectionChanged =
                    currentSelectedSwitchId != lastHandledSwitchId ||
                    currentSelectedPortNumber != lastHandledPortNumber;

                if (selectionChanged)
                {
                    lastHandledSwitchId = currentSelectedSwitchId;
                    lastHandledPortNumber = currentSelectedPortNumber;

                    currentPortStatusResponse = null; // neutral reset vid ny request
                    currentStatusIsSuccess = false;
                    currentRequestStateText = "LOADING...";

                    if (backendBridge != null)
                    {
                        backendBridge.RequestStatusForCurrentSelection();
                    }
                }

                string statusText = GetCurrentPortStatus();
                portText.text = "Switch: " + currentSelectedSwitchId + " | Port: " + currentSelectedPortNumber + " | Träffar: " + port.portName + " | Status: " + statusText;
                centerDot.color = Color.green;
            }
            else
            {
                portText.text = "Ingen port träffad";
                centerDot.color = Color.red;
            }
        }
        else
        {
            portText.text = "Ingen port träffad";
            centerDot.color = Color.red;
        }
    }

    public void SetCurrentSwitchId(string switchId)
    {
        currentSelectedSwitchId = switchId;
    }

    public PortSelectionRequest GetCurrentPortSelectionRequest()
    {
        if (string.IsNullOrEmpty(currentSelectedSwitchId) || string.IsNullOrEmpty(currentSelectedPortNumber))
            return null;

        return new PortSelectionRequest
        {
            switchId = currentSelectedSwitchId,
            portNumber = currentSelectedPortNumber
        };
    }

    public void ApplyPortStatusResponse(PortStatusResponse response)
    {
        if (response == null)
            return;

        if (string.IsNullOrEmpty(response.switchId) || string.IsNullOrEmpty(response.portNumber))
            return;

        if (response.switchId != currentSelectedSwitchId || response.portNumber != currentSelectedPortNumber)
            return;

        currentPortStatusResponse = response;
        currentStatusIsSuccess = true;
        currentRequestStateText = null;
    }

    public void ApplyRequestError(string switchId, string portNumber, string errorMessage)
    {
        if (string.IsNullOrEmpty(switchId) || string.IsNullOrEmpty(portNumber))
            return;

        if (switchId != currentSelectedSwitchId || portNumber != currentSelectedPortNumber)
            return;

        currentPortStatusResponse = null;
        currentStatusIsSuccess = false;
        currentRequestStateText = string.IsNullOrEmpty(errorMessage) ? "REQUEST FAILED" : errorMessage;
    }

    public void ApplyNoResponse(string switchId, string portNumber)
    {
        if (string.IsNullOrEmpty(switchId) || string.IsNullOrEmpty(portNumber))
            return;

        if (switchId != currentSelectedSwitchId || portNumber != currentSelectedPortNumber)
            return;

        currentPortStatusResponse = null;
        currentStatusIsSuccess = false;
        currentRequestStateText = "NO RESPONSE";
    }

    public void ApplyMockStatusForCurrentPort(string status)
    {
        if (string.IsNullOrEmpty(currentSelectedSwitchId) || string.IsNullOrEmpty(currentSelectedPortNumber))
            return;

        ApplyPortStatusResponse(new PortStatusResponse
        {
            switchId = currentSelectedSwitchId,
            portNumber = currentSelectedPortNumber,
            status = status
        });
    }

    private string GetCurrentPortStatus()
    {
        if (!string.IsNullOrEmpty(currentRequestStateText))
            return currentRequestStateText;

        if (!currentStatusIsSuccess)
            return "UNKNOWN";

        if (currentPortStatusResponse == null)
            return "UNKNOWN";

        if (currentPortStatusResponse.switchId != currentSelectedSwitchId)
            return "UNKNOWN";

        if (currentPortStatusResponse.portNumber != currentSelectedPortNumber)
            return "UNKNOWN";

        if (string.IsNullOrEmpty(currentPortStatusResponse.status))
            return "UNKNOWN";

        return currentPortStatusResponse.status;
    }


    private string ExtractPortNumber(string portName)
    {
        if (string.IsNullOrEmpty(portName))
            return null;

        if (portName.StartsWith("Port "))
            return portName.Replace("Port ", "");

        return portName;
    }
}