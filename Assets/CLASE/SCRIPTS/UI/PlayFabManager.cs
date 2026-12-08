using System;
using System.Threading.Tasks;
using PlayFab;
using PlayFab.ClientModels;
using PlayFab.Json;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PlayFabManager : MonoBehaviour
{
    [SerializeField] private GameObject loginPanel;
    [SerializeField] private GameObject createAccountPanel;
    [SerializeField] private startScreenController startScreen;
    [SerializeField] private ErrorWindow errorWindow;

    [SerializeField] private TMP_InputField loginEmailInput;
    [SerializeField] private TMP_InputField loginPasswordInput;

    [SerializeField] private TMP_InputField registerEmailInput;
    [SerializeField] private TMP_InputField registerUsernameInput;
    [SerializeField] private TMP_InputField registerPasswordInput;

    [SerializeField] private TMP_Text highScoreText;
    [SerializeField] private TMP_Text winsText;
    [SerializeField] private Image profileIconImage;
    [SerializeField] private Sprite[] profileIconSprites;

    public static bool isLoggedIn;

    private int profileIconIndex;
    private bool waitingResponse;
    private bool requestSucceeded;

    public void showCreateAccountPanel()
    {
        loginPanel.SetActive(false);
        createAccountPanel.SetActive(true);
    }

    public void showLoginPanel()
    {
        createAccountPanel.SetActive(false);
        loginPanel.SetActive(true);
    }

    public async void createAccount()
    {
        RegisterPlayFabUserRequest request = new RegisterPlayFabUserRequest();
        request.Email = registerEmailInput.text;
        request.Username = registerUsernameInput.text;
        request.Password = registerPasswordInput.text;

        startRequest();
        PlayFabClientAPI.RegisterPlayFabUser(request, onCreateAccountSuccess, onPlayFabError);
        await waitForResponse();

        if (requestSucceeded)
        {
            isLoggedIn = true;
            loadPlayerProfile();
            createAccountPanel.SetActive(false);
            startScreen.showMainMenu();
        }
    }

    public async void login()
    {
        LoginWithEmailAddressRequest request = new LoginWithEmailAddressRequest();
        request.Email = loginEmailInput.text;
        request.Password = loginPasswordInput.text;

        startRequest();
        PlayFabClientAPI.LoginWithEmailAddress(request, onLoginSuccess, onPlayFabError);
        await waitForResponse();

        if (requestSucceeded)
        {
            isLoggedIn = true;
            loadPlayerProfile();
            loginPanel.SetActive(false);
            startScreen.showMainMenu();
        }
    }

    public void showLoginOrMenu()
    {
        if (isLoggedIn)
        {
            loadPlayerProfile();
            startScreen.showMainMenu();
        }
        else
        {
            loginPanel.SetActive(true);
        }
    }

    [ContextMenu("Hola Mundo")]
    public async void HolaMundo()
    {
        try
        {
            var helloWorldTask = await CallHelloWorldTask();

            var json = (JsonObject)PlayFabSimpleJson.DeserializeObject(helloWorldTask.FunctionResult.ToString());

            Debug.Log(json["messageValue"]);
        }
        catch (Exception error)
        {
            Debug.Log(error);
        }
    }

    public async Task<ExecuteCloudScriptResult> CallHelloWorldTask()
    {
        var taskSource = new TaskCompletionSource<ExecuteCloudScriptResult>();

        var request = new ExecuteCloudScriptRequest()
        {
            FunctionName = "helloWorld",
            RevisionSelection = CloudScriptRevisionOption.Live,
            FunctionParameter = new
            {
                textValue = "uwu",
                numberValue = 7,
                boolValue = false
            }
        };

        PlayFabClientAPI.ExecuteCloudScript(request,
            resultCallback => taskSource.SetResult(resultCallback),
            errorCallback => taskSource.SetException(new Exception(errorCallback.ErrorMessage)));

        return await taskSource.Task;
    }

    [ContextMenu("Subir Datos")]
    public async void SubirDatos()
    {
        try
        {
            var uploadTask = await CallCloudScriptTask("uploadPlayerData", new
            {
                textValue = "TextoHolis",
                numberValue = 7,
                boolValue = false
            });

            var json = (JsonObject)PlayFabSimpleJson.DeserializeObject(uploadTask.FunctionResult.ToString());

            Debug.Log(json["messageValue"]);
        }
        catch (Exception error)
        {
            Debug.Log(error);
        }
    }

    [ContextMenu("Conseguir Datos")]
    public async void ConseguirDatos()
    {
        try
        {
            var dataTask = await CallCloudScriptTask("getPlayerData", null);

            var json = (JsonObject)PlayFabSimpleJson.DeserializeObject(dataTask.FunctionResult.ToString());

            Debug.Log("Texto: " + json["texto"]);
            Debug.Log("Numero: " + json["numero"]);
            Debug.Log("Bool: " + json["bool"]);
        }
        catch (Exception error)
        {
            Debug.Log(error);
        }
    }

    public async void loadPlayerProfile()
    {
        try
        {
            var profileTask = await CallCloudScriptTask("getPlayerProfile", null);

            var json = (JsonObject)PlayFabSimpleJson.DeserializeObject(profileTask.FunctionResult.ToString());

            highScoreText.text = "High Score: " + json["highScore"] + " kills";
            winsText.text = "Partidas ganadas: " + json["wins"];
            profileIconIndex = Convert.ToInt32(json["profileIcon"]);
            showProfileIcon();
        }
        catch (Exception)
        {
            errorWindow.showError("No se pudieron cargar tus datos", false);
        }
    }

    public async void changeProfileIcon()
    {
        profileIconIndex = profileIconIndex + 1;
        if (profileIconIndex >= profileIconSprites.Length)
        {
            profileIconIndex = 0;
        }
        showProfileIcon();

        try
        {
            await CallCloudScriptTask("saveProfileIcon", new
            {
                iconIndex = profileIconIndex
            });
        }
        catch (Exception)
        {
            errorWindow.showError("No se pudo guardar el ícono", false);
        }
    }

    public async void reportMatchResult(int kills, bool won)
    {
        try
        {
            await CallCloudScriptTask("reportMatchResult", new
            {
                kills = kills,
                won = won
            });
        }
        catch (Exception)
        {
        }
    }

    private void showProfileIcon()
    {
        if (profileIconIndex < 0 || profileIconIndex >= profileIconSprites.Length)
        {
            profileIconIndex = 0;
        }
        profileIconImage.sprite = profileIconSprites[profileIconIndex];
    }

    public async Task<ExecuteCloudScriptResult> CallCloudScriptTask(string functionName, object parameters)
    {
        var taskSource = new TaskCompletionSource<ExecuteCloudScriptResult>();

        var request = new ExecuteCloudScriptRequest()
        {
            FunctionName = functionName,
            RevisionSelection = CloudScriptRevisionOption.Live,
            FunctionParameter = parameters
        };

        PlayFabClientAPI.ExecuteCloudScript(request,
            resultCallback => taskSource.SetResult(resultCallback),
            errorCallback => taskSource.SetException(new Exception(errorCallback.ErrorMessage)));

        return await taskSource.Task;
    }

    private void startRequest()
    {
        waitingResponse = true;
        requestSucceeded = false;
    }

    private async Task waitForResponse()
    {
        while (waitingResponse)
        {
            await Task.Yield();
        }
    }

    private void onCreateAccountSuccess(RegisterPlayFabUserResult result)
    {
        requestSucceeded = true;
        waitingResponse = false;
    }

    private void onLoginSuccess(LoginResult result)
    {
        requestSucceeded = true;
        waitingResponse = false;
    }

    private void onPlayFabError(PlayFabError error)
    {
        requestSucceeded = false;
        waitingResponse = false;
        errorWindow.showError(getPlayFabErrorMessage(error), false);
    }

    private string getPlayFabErrorMessage(PlayFabError error)
    {
        if (error.Error == PlayFabErrorCode.InvalidEmailOrPassword || error.Error == PlayFabErrorCode.AccountNotFound)
        {
            return "Correo o contraseña incorrectos";
        }
        if (error.Error == PlayFabErrorCode.InvalidEmailAddress)
        {
            return "El correo no es válido";
        }
        if (error.Error == PlayFabErrorCode.InvalidUsername)
        {
            return "El usuario debe tener de 3 a 20 caracteres, solo letras y números";
        }
        if (error.Error == PlayFabErrorCode.InvalidPassword)
        {
            return "La contraseña debe tener de 6 a 100 caracteres";
        }
        if (error.Error == PlayFabErrorCode.EmailAddressNotAvailable)
        {
            return "Ese correo ya tiene una cuenta";
        }
        if (error.Error == PlayFabErrorCode.UsernameNotAvailable)
        {
            return "Ese usuario ya existe";
        }
        if (error.Error == PlayFabErrorCode.InvalidParams)
        {
            return "Revisa los campos: correo válido, usuario de 3 a 20 caracteres y contraseña de 6 a 100";
        }
        if (error.Error == PlayFabErrorCode.ConnectionError)
        {
            return "No hay conexión con el servidor de cuentas";
        }
        return "No se pudo completar: " + error.ErrorMessage;
    }
}