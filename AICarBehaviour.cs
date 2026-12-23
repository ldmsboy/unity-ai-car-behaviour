#region AICarBehaviour

//Este script detecta la velocidad del automóvil de IA para ver si está atascado, por lo que comenzará a retroceder durante 1 segundo para volver a la pista
//Además, usa un Colisionador de cajas con la opción IsTrigger marcada para ver si un auto AI o el auto del jugador están frente a este auto y frenará
public class AICarBehaviour : MonoBehaviour
{
    CarController AICarController;
    private Rigidbody AICarRigidbody;
    private float AICarSpeed;
    private int CheckReverse, StartReverse;
    private float NormalTorque, NormalSteering, NormalTopspeed;
    private WheelCollider[] AllWheelColliders;

    void Start()
    {
        StartCoroutine(CheckReverseCoroutine());
        AICarRigidbody = GetComponent<Rigidbody>();
        AICarController = gameObject.GetComponentInParent(typeof(CarController)) as CarController;
        AllWheelColliders = GetComponentsInChildren<WheelCollider>();
        NormalTorque = AICarController.m_FullTorqueOverAllWheels;
        NormalSteering = AICarController.m_MaximumSteerAngle;
        NormalTopspeed = AICarController.m_Topspeed;
    }

    IEnumerator CheckReverseCoroutine()
    {
        // El script esperará 3 segundos para que el auto de IA pueda obtener suficiente velocidad después de comenzar la carrera
        // De lo contrario, si no espera, el automóvil siempre arranca a velocidad 0, por lo que activará la rutina inversa
        yield return new WaitForSeconds(3);
        CheckReverse = 1;//Ahora que pasaron 3 segundos, podemos verificar si el automóvil AI necesita usar el 1 segundo en reversa.
        yield return null;
    }

    private void Update()
    {
        AICarSpeed = AICarRigidbody.velocity.magnitude;//velocidad del carro IA
        if (AICarSpeed < 0.25f && CheckReverse == 1)//si la velocidad del automóvil de IA llega a una velocidad cercana a cero (0.25f)
        {
            CheckReverse = 0;//dejar de comprobar si necesita un reverso
            StartReverse = 1;//y empezar uno
        }

        if (StartReverse == 1)//comenzando la reversa:
        {
            //invertir el torque del auto para que comience a ir en reversa
            AICarController.m_FullTorqueOverAllWheels = (AICarController.m_FullTorqueOverAllWheels * -1);
            AICarController.m_MaximumSteerAngle = 0;//el coche no gira
            StartReverse = 0;//deja esto desactivado para que podamos usarlo nuevamente en futuros reveses en la misma carrera
            StartCoroutine(ReverseCoroutine());//inicia la rutina inversa
        }
    }

    IEnumerator ReverseCoroutine()
    {
        foreach (WheelCollider wc in AllWheelColliders)
            wc.enabled = false;
        foreach (WheelCollider wc in AllWheelColliders)
            wc.enabled = true;
        //la rutina de reversa esperara 1 segundo con el auto en reversa y sin girar
        yield return new WaitForSeconds(1);
        //después de eso, traerá de vuelta el torque normal del automóvil para que avance nuevamente
        AICarController.m_FullTorqueOverAllWheels = AICarController.m_FullTorqueOverAllWheels + NormalTorque + NormalTorque;
        //después de un segundo, el automóvil podrá volver a girar
        yield return new WaitForSeconds(1);
        AICarController.m_MaximumSteerAngle = NormalSteering;
        //y después de un último segundo, ahora podemos verificar nuevamente si el automóvil AI necesita otra marcha atrás
        yield return new WaitForSeconds(1);
        CheckReverse = 1;
        yield return null;
    }

    //compruebe si hay un jugador o un automovil AI dentro de la caja colisionador y freno
    void OnTriggerEnter(Collider col)
    {
        if (col.tag == "Player" || col.tag == "AICarCollider")
        {
            AICarController.m_Topspeed = 15;//los frenos en realidad están reduciendo la velocidad máxima del automóvil
        }
    }
    //si la IA/coche del jugador sale del colisionador de cajas:
    void OnTriggerExit(Collider col)
    {
        if (col.tag == "Player" || col.tag == "AICarCollider")
        {
            AICarController.m_Topspeed = NormalTopspeed;//traer de vuelta la velocidad máxima normal
        }
    }
}

#endregion

#region AICarTrack

public class AICarTrack : MonoBehaviour
{
    //Este script moverá el rastreador de waypoints de IA cuando el automóvil de IA active un punto. El coche AI siempre seguirá al rastreador.
    //y el rastreador tomará la posición del próximo punto que se coloque en la pista
    private GameObject Point;
    private int CurrentPoint;
    private string AICarName;

    private void Start()
    {
        CurrentPoint = 1;// al comienzo de la carrera, el automóvil de IA conducirá hasta el primer objeto de punto de referencia de IA

        if (gameObject.name.Length == 13)//el nombre del número de un dígito tiene 13 caracteres (por ejemplo: TrackerAICar2)
        {
            AICarName = gameObject.name.Substring(gameObject.name.Length - 6);//obtener los últimos 6 caracteres (por ejemplo: AICar2)
        }
        if (gameObject.name.Length == 14)//el nombre de los números de dos dígitos tiene 14 caracteres (por ejemplo: TrackerAICar24)
        {
            AICarName = gameObject.name.Substring(gameObject.name.Length - 7);//obtener los últimos 7 caracteres (por ejemplo: AICar24)
        }
    }

    void Update()
    {
        Point = GameObject.Find("Point" + CurrentPoint);    //el script buscará el siguiente punto automáticamente
        this.transform.position = Point.transform.position; //luego, obtendrá la posición del punto y moverá el rastreador allí 
    }

    IEnumerator OnTriggerEnter(Collider collision)
    {
        if (collision.gameObject.name == AICarName)//Si se detecta el colisionador AICar
        {
            this.GetComponent<BoxCollider>().enabled = false;//el colisionador se desactivará para evitar activar el doble del punto AI
            CurrentPoint += 1;//el punto de IA que seguirá el coche de IA ahora será el siguiente
            if (GameObject.Find("Point" + CurrentPoint) == null)//si el siguiente punto no existe, eso significa que el último punto fue pasado
            {
                CurrentPoint = 1;//por lo que volverá a la primera
            }
            //ahora que completamos la siguiente asignación de puntos de IA:
            yield return new WaitForSeconds(0.1f);
            this.GetComponent<BoxCollider>().enabled = true;//Podemos encender el colisionador nuevamente, porque ya estará en la siguiente posición del punto
        }
        //you can add as many points as you need from the Unity hirearchy, remember to put "Point" and the number next to it (i.e: Point13)
        //luego, puede mover libremente la transformación para mover el punto donde desee y el rastreador se moverá hacia el automóvil, haciendo que el automóvil AI lo siga
    }
}

#endregion

#region BotSelector

//este script se usa en el selector de bots del menú de play
public class BotSelector : MonoBehaviour
{
    private List<GameObject> AICarsList = new List<GameObject>();
    private GameObject[] AICars;
    public GameObject BotUp, BotDown, Bots, BotsPanel;//aquí declaramos todos los botones y etiquetas que vamos a utilizar
    public static int nBots;//aquí creamos un int STATIC para importarlo desde el script BotsSelectedManager.cs
    [Header("Change the maximum of bots here:")]
    //public int MaximumBots;
    private int ReactivatePlusButton;

    private void Start()
    {
        nBots = 1;//al comienzo del juego, el número de bots seleccionados es 1

        AICars = FindObjectsOfType(typeof(GameObject)) as GameObject[];
        foreach (GameObject go in AICars)
        {
            if (go.name.Contains("AICar"))
            {
                AICarsList.Add(go);
            }
        }

        ReactivatePlusButton = (AICarsList.Count / 2);
        ReactivatePlusButton--;
    }

    public void Update()
    {
        //nBots = numero de bots
        nBots = Convert.ToInt16(Bots.GetComponent<Text>().text);
    }
    //con el botón + en el juego, se llama al void Up y se agrega 1 bot más a la carrera
    public void Up()
    {
        nBots = Convert.ToInt32(Bots.GetComponent<Text>().text) + 1;//el número de bots seleccionados aumenta 1
        Bots.GetComponent<Text>().text = Convert.ToString(nBots);//aquí convertimos el int en cadena para mostrarlo en el texto de la interfaz de usuario del panel de bots
        //el maximo de bots es 3 y desactiva el boton +
        //IMPORTANTE: cambiar el máximo de bots desde el inspector de Unity
        if (Bots.GetComponent<Text>().text == (AICarsList.Count / 2).ToString())//maximo de bots
        {
            BotUp.SetActive(false);//se desactiva e bot + boton porque no se pueden agregar mas bots
        }
        //reactivar - boton
        if (Bots.GetComponent<Text>().text == "2")
        {
            BotDown.SetActive(true);//botón - se vuelve a activar porque el número de bots seleccionados no es 1 (el mínimo)
        }
    }
    //con el botón - en el juego, se llama al void Down y se elimina 1 bot de la carrera
    public void Down()
    {
        nBots = Convert.ToInt32(Bots.GetComponent<Text>().text) - 1;//el número de bots seleccionados va 1 menos
        Bots.GetComponent<Text>().text = Convert.ToString(nBots);//aquí convertimos el int en string para mostrarlo en el texto de la interfaz de usuario del panel de bots
        //el min de bots es 1 y desactiva el boton -
        if (Bots.GetComponent<Text>().text == "1")
        {
            BotDown.SetActive(false);
        }
        //reactivar button +
        if (Bots.GetComponent<Text>().text == ReactivatePlusButton.ToString())
        {
            BotUp.SetActive(true);//si vas al número inferior al máximo de bots, el botón + se reactiva
        }
    }
}


#endregion

#region BotsSelectedManager

public class BotsSelectedManager : MonoBehaviour
{
    private GameObject[] AICars;
    private string AICarString;
    private int AICarNumber;

    void Awake()
    {
        AICars = FindObjectsOfType(typeof(GameObject)) as GameObject[];
        foreach (GameObject go in AICars)
        {
            if (go.name.Contains("AICar"))
            {
                if (go.name.Length == 6)//número de un dígito 'El nombre del automóvil AI' tiene 6 caracteres (por ejemplo: AICar4)
                {
                    AICarString = go.name.Substring(go.name.Length - 1);//obtener solo el número del nombre (el último carácter)
                    AICarNumber = int.Parse(AICarString);
                }
                else if (go.name.Length == 7)//número de dos dígitos 'El nombre del automóvil AI' tiene 7 caracteres (por ejemplo: AICar15)
                {
                    AICarString = go.name.Substring(go.name.Length - 2);//obtener el número del nombre (los últimos 2 caracteres)
                    AICarNumber = int.Parse(AICarString);
                }

                if (go.name == "AICar" + AICarNumber)
                {
                    if (AICarNumber > BotSelector.nBots)
                    {
                        go.SetActive(false);
                    }
                }
            }
        }
    }
}


#endregion

#region CameraChange

public class CameraChange : MonoBehaviour
{
    //cambie la cámara activa durante la carrera con la tecla V, en el administrador de entrada puede cambiar la clave en la entrada Viewmode
    public Camera NormalCam, FarCam, FPCam;//configure las diferentes cámaras desde el inspector o agregue más aquí
    [Header("Edit > Project Settings > Input - Set your axes name here:")]
    public string ButtonName;
    private int CamMode;

    void Update()
    {
        if (Input.GetButtonDown(ButtonName))//si presionas el boton de cambio de teclado de camara
        {
            if (CamMode == 2)//una vez que llegas a la última cámara
            {
                CamMode = 0;//vuelves a la primera
            }
            else
            {
                CamMode += 1;//si no estás en la última cámara, se muestra la siguiente
            }
            StartCoroutine(ChangeCamera());//la cámara cambia debido a la corrutina ChangeCamera
        }
    }

    IEnumerator ChangeCamera()
    {
        yield return new WaitForSeconds(0.01f);//espera el siguiente cuadro
        //and sets the corresponding camera for each number and deactivates the other ones
        if (CamMode == 0)
        {
            NormalCam.gameObject.SetActive(true);
            FPCam.gameObject.SetActive(false);
        }
        if (CamMode == 1)
        {
            FarCam.gameObject.SetActive(true);
            NormalCam.gameObject.SetActive(false);
        }
        if (CamMode == 2)
        {
            FPCam.gameObject.SetActive(true);
            FarCam.gameObject.SetActive(false);
        }
    }
}

#endregion

#region CarCamera

public class CarCamera : MonoBehaviour
{
    Transform rootNode;
    Transform car;
    Rigidbody carPhysics;
    GameObject PlayerCar;
    public float posX, posY, posZ;
    public float rotX;

    [Tooltip("Si la velocidad del automóvil es inferior a este valor, la cámara mirará hacia adelante de manera predeterminada.")]
    public float rotationThreshold = 1f;

    [Tooltip("Qué tan cerca sigue la cámara la posición del automóvil. Cuanto menor sea el valor, más se retrasará la cámara.")]
    public float cameraStickiness = 10.0f;

    [Tooltip("Qué tan cerca coincide la cámara con el vector de velocidad del automóvil. Cuanto más bajo sea el valor, más suaves serán las rotaciones de la cámara, pero demasiado hace que no puedas ver a dónde vas.")]
    public float cameraRotationSpeed = 5.0f;

    private void Start()
    {
        PlayerCar = GameObject.FindGameObjectWithTag("PlayerCar");
    }

    void LateUpdate()
    {
        GetComponent<Camera>().transform.Translate(posX, posY, posZ);
        float rotZ = GetComponent<Camera>().transform.eulerAngles.z;
        GetComponent<Camera>().transform.Rotate(rotX, 0, -rotZ);
        rootNode = GetComponent<Transform>();
        car = PlayerCar.GetComponent<Transform>();
        carPhysics = PlayerCar.GetComponent<Rigidbody>();
        Quaternion look;

        // Mueve la cámara para que coincida con la posición del coche.
        rootNode.position = Vector3.Lerp(rootNode.position, car.position, cameraStickiness * Time.fixedDeltaTime);

        // Si el automóvil no se mueve, por defecto mira hacia adelante. Evita que la cámara se asuste con una velocidad cero al ponerla en un Quaternion.LookRotation
        if (carPhysics.velocity.magnitude < rotationThreshold)
            look = Quaternion.LookRotation(car.forward);
        else
            look = Quaternion.LookRotation(carPhysics.velocity.normalized);

        // Gire la cámara hacia el vector de velocidad.
        look = Quaternion.Slerp(rootNode.rotation, look, cameraRotationSpeed * Time.fixedDeltaTime);
        rootNode.rotation = look;
    }
}

#endregion

#region CarControlActive

public class CarControlActive : MonoBehaviour
{
    //Activa los controles del coche después de la cuenta atrás de la carrera (3, 2, 1, ya)
    //Este script se activa desde el script "Countdown"
    private FreezePos[] FreezeScripts;
    private UnfreezePos[] UnfreezeScripts;
    private CarAIControl[] CarAIControlScripts;
    private AICarBehaviour[] AICarBehaviourScripts;

    void Start()
    {
        FreezeScripts = FindObjectsOfType(typeof(FreezePos)) as FreezePos[];
        UnfreezeScripts = FindObjectsOfType(typeof(UnfreezePos)) as UnfreezePos[];
        CarAIControlScripts = FindObjectsOfType(typeof(CarAIControl)) as CarAIControl[];
        AICarBehaviourScripts = FindObjectsOfType(typeof(AICarBehaviour)) as AICarBehaviour[];
        foreach (FreezePos fp in FreezeScripts)
            fp.enabled = false;
        foreach (UnfreezePos up in UnfreezeScripts)
            up.enabled = true;
        foreach (CarAIControl cc in CarAIControlScripts)
            cc.enabled = true;
        foreach (AICarBehaviour ac in AICarBehaviourScripts)
            ac.enabled = true;
    }
}

#endregion

#region Continue

//este script se usa en el botón Jugar del primer menú y el botón Continuar cuando terminas la carrera
public class Continue : MonoBehaviour
{
    public GameObject RaceUI, LapsBotsPanel, Countdown, FinishCamera, Checkpoints, LapsSelected, BotsSelected;
    //también, se usa si le damos a reiniciar en el menú de pausa
    public void Restart()
    {   //void Restart se usa en los botones de continuar cuando terminamos la carrera y en el botón de retorno del menú de pausa.
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);//so it will restart the game's scene
    }
    //si le damos al play en el menú al inicio de la escena usaremos el Play void:
    public void Play()
    {   //todas las cosas de carreras se encienden
        RaceUI.SetActive(true); //interfaz de usuario de carreras
        Countdown.SetActive(true);  //countdown UI (3,2,1,go)
        Checkpoints.SetActive(true); //checkpoints de la pista de carreras
        LapsSelected.SetActive(true); //activar el texto de la race-UI de requisito de vuelta
        BotsSelected.SetActive(true); //Apaga los bots dependiendo de la cantidad seleccionada por el jugador.
        LapsBotsPanel.SetActive(false); //apagamos el panel de inicio con las vueltas y bots
        FinishCamera.SetActive(false); //y la camara se apaga tambien, para usar la del player car
    }

    public void StartMenu()
    {

        SceneManager.LoadScene(0, LoadSceneMode.Single);
    }
}

#endregion

#region Countdown

//este guión se utiliza al comienzo de la carrera para mostrar un 3, 2, 1, Go countdown
public class Countdown : MonoBehaviour
{
    public GameObject CountDown, LapTimer, CarControls;//objetos de carrera que usaremos en la corrutina
    public AudioSource GetReady, GoAudio;//lo mismo con los objetos de audio

    void Start()
    {
        StartCoroutine(CountStart());//cuando le damos al play en el primer menú, este script se activa y comienza la rutina de cuenta regresiva
    }

    IEnumerator CountStart()
    {
        //Establece el tiempo de carrera en 0 cuando comienza la carrera
        LapTimeManager.MinuteCount = 0; LapTimeManager.SecondCount = 0; LapTimeManager.MilliCount = 0;
        //3, 2, 1 Countdown
        yield return new WaitForSeconds(0.5f);
        CountDown.GetComponent<Text>().text = "3";//Nosotros comenzamos con el 3
        GetReady.Play();//reproducir el ruido de preparación (campana de tono normal)
        CountDown.SetActive(true);//y lo activa en UI del juego
        yield return new WaitForSeconds(1);//despues de un segundo
        CountDown.SetActive(false);//apaga la UI
        CountDown.GetComponent<Text>().text = "2";//cambia a 2
        GetReady.Play();//reproducir el ruido de preparación (campana de tono normal)
        CountDown.SetActive(true);//y activarlo en la interfaz de usuario del juego
        yield return new WaitForSeconds(1);//mismo proceso para el número 1 después de otro segundo
        CountDown.SetActive(false);
        CountDown.GetComponent<Text>().text = "1";
        GetReady.Play();
        CountDown.SetActive(true);
        //y ahora que han pasado 3 segundos, es hora de comenzar la carrera
        yield return new WaitForSeconds(1);
        CountDown.SetActive(false);//apaga los numeros del countdown UI 
        GoAudio.Play();//toca el ruido de ir (campana de tono alto)
        LapTimer.SetActive(true);//hacer que el tiempo de carrera comience a correr (LapTimeManager.cs script)
        CarControls.SetActive(true);//y activa el jugador y los controles de carros de las AI bots (CarControlActive.cs script)
    }
}

#endregion

#region FreezePos

public class FreezePos : MonoBehaviour
{
    Rigidbody m_Rigidbody;

    void Update()
    {
        m_Rigidbody = GetComponent<Rigidbody>();
        m_Rigidbody.constraints = RigidbodyConstraints.FreezePositionX | RigidbodyConstraints.FreezePositionZ | RigidbodyConstraints.FreezeRotation;
    }
}


#endregion

#region LapSelector

//this script is used in the lap selector from the play menu scene
public class LapSelector : MonoBehaviour
{
    public GameObject LapUp, LapDown, Laps, LapsPanel;//here we declare all the buttons and labels that we are going to use
    public static int nLaps;//here we create a STATIC int to import it from the script LapsSelectedManager.cs
    private int ModeSelection;//import the game mode that player selected
    [Header("Change the maximum of laps here:")]
    public int MaximumLaps;
    private int ReactivatePlusButton;

    private void Start()
    {
        ReactivatePlusButton = MaximumLaps - 1;
    }

    public void Update()
    {
        //al comienzo del juego, el número de vueltas seleccionadas es 2
        nLaps = Convert.ToInt16(Laps.GetComponent<Text>().text);//luego, revisamos cada cuadro para ver si el jugador cambió el número de vueltas seleccionadas              
    }
    //con el boton + en el juego se llama al void Up y se agrega 1 vuelta mas a la carrera
    public void Up()
    {
        nLaps = Convert.ToInt32(Laps.GetComponent<Text>().text) + 1;//el número de vueltas seleccionadas aumenta 1
        Laps.GetComponent<Text>().text = Convert.ToString(nLaps);//aquí convertimos el int en cadena para mostrarlo en el texto de la interfaz de usuario del panel de vueltas
        //el max de vueltas es 5 y se desactiva el boton +
        //IMPORTANTE: si quieres más de 5 vueltas cambia el máximo desde el Unity Inspector
        if (Laps.GetComponent<Text>().text == MaximumLaps.ToString())//maximumo de vueltas
        {
            LapUp.SetActive(false);//desactiva el botón lap + porque no puedes agregar más vueltas una vez que alcanzas el máximo
        }
        //reactivar el boton -
        if (Laps.GetComponent<Text>().text == "3")
        {
            LapDown.SetActive(true);//si pasa de 2 (mínimo) a 3, el botón - se reactiva
        }
    }
    //con el botón - en el juego, se anuncia el nulo Abajo y se elimina 1 vuelta de la carrera
    public void Down()
    {
        nLaps = Convert.ToInt32(Laps.GetComponent<Text>().text) - 1;//el número de vueltas seleccionadas va 1 menos
        Laps.GetComponent<Text>().text = Convert.ToString(nLaps);//aquí convertimos el int en cadena para mostrarlo en el texto de la interfaz de usuario del panel de vueltas
        //el min de vueltas es 2 y se desactiva el boton -
        if (Laps.GetComponent<Text>().text == "2")
        {
            LapDown.SetActive(false);
        }
        //reactia el boton + 
        if (Laps.GetComponent<Text>().text == ReactivatePlusButton.ToString())
        {
            LapUp.SetActive(true);//si vas al número uno menos del máximo de vueltas, el botón + se reactiva
        }
    }
}

#endregion

#region LapSelectedManager

//a partir de este script, mostraremos en la interfaz de usuario de carreras el requisito de vuelta con el número de vueltas seleccionadas
public class LapsSelectedManager : MonoBehaviour
{
    public GameObject LapRequirement;//declarar la etiqueta de requisitos de vueltas del Canvas

    private void Start()
    {
        LapRequirement.SetActive(true);//enciende la etiqueta
        LapRequirement.GetComponent<Text>().text = Convert.ToString(LapSelector.nLaps);//y aplicar la cantidad de vueltas seleccionadas como texto
    }
}


#endregion

#region LapTimeManager

//este script hace que el tiempo de carrera funcione
public class LapTimeManager : MonoBehaviour
{
    public static int MinuteCount, SecondCount;//minutos y segundos son enteros
    public static float MilliCount;//los milisegundos son flotantes
    public static string MilliDisplay;//los milisegundos también se indican como cadenas para mostrar menos números después de la coma (,)
    public GameObject MinuteBox, SecondBox, MilliBox;//y necesitamos 3 objetos de juego en el lienzo para mostrar los valores en race UI

    //este vacío hará funcionar el cronómetro de la carrera
    void Update()
    {
        MilliCount += Time.deltaTime * 10;
        MilliDisplay = MilliCount.ToString("F0");//aquí establecemos los números de visualización de milisegundos después de la coma
        MilliBox.GetComponent<Text>().text = "" + MilliDisplay;

        if (MilliCount >= 10)
        {
            MilliCount = 0;
            SecondCount += 1;
        }

        if (SecondCount <= 9)
        {
            SecondBox.GetComponent<Text>().text = "0" + SecondCount + ".";
        }
        else
        {
            SecondBox.GetComponent<Text>().text = "" + SecondCount + ".";
        }

        if (SecondCount >= 60)
        {
            SecondCount = 0;
            MinuteCount += 1;
        }

        if (MinuteCount <= 9)
        {
            MinuteBox.GetComponent<Text>().text = "0" + MinuteCount + ":";
        }
        else
        {
            MinuteBox.GetComponent<Text>().text = "" + MinuteCount + ":";
        }
    }
}

#endregion

#region RaceFinish

//este script se usa cuando el jugador completa todas las vueltas de la carrera (cuando termina la carrera)
public class RaceFinish : MonoBehaviour
{
    //la cámara de acabado se activa
    public GameObject FinishCam;
    //viewmodes se desactiva para que no puedas cambiar la cámara una vez que termine la carrera
    public GameObject ViewModes;
    //Race UI se desactiva una vez que termina la carrera
    public GameObject PosDisplay, PauseButton, Panel1, Panel2;
    //los diferentes paneles de meta (si ganas la carrera o la pierdes)
    public GameObject FinishPanelWin, FinishPanelLose;

    void OnTriggerEnter()//el activador de final de carrera se activará cuando el script ChkManager.cs detecte que completó todas las vueltas
    {
        this.GetComponent<BoxCollider>().enabled = false;//el colisionador de gatillo de final de carrera se apaga para evitar disparar dos veces
        FinishCam.SetActive(true);//la cámara de acabado se activa
        //Race UI se desactiva una vez que finaliza la carrera
        PauseButton.SetActive(false); Panel1.SetActive(false); Panel2.SetActive(false);
        //viewmodes se desactiva para que no puedas cambiar la cámara una vez que termine la carrera
        ViewModes.SetActive(false);

        //si ganas (terminas en 1ª posición)
        if (PosDisplay.GetComponent<Text>().text == "1ª posición")
        {
            FinishPanelWin.SetActive(true);//el panel de ganar se enciende
            FinishPanelLose.SetActive(false);//perder panel se apaga
        }
        //pierdes (no 1er puesto)
        else
        {
            FinishPanelWin.SetActive(false);//el panel de ganar se apaga
            FinishPanelLose.SetActive(true);//perder panel se enciende
            AudioListener.volume = 0f;//el audio se apaga
            Time.timeScale = 0;//el tiempo se detiene
        }
    }
}

#endregion

#region TimeScript

public class TimeScript : MonoBehaviour
{
    //este script se usa para pausar/reanudar el tiempo cuando finaliza la carrera o en el menú de pausa
    //también presionando la pestaña puede ir 3 veces más rápido (consejo: pausar y salir de la pausa con la tecla 'esc' para volver a la velocidad normal)
    public GameObject PauseMenu;
    public bool Paused;

    public void TimeScale0()
    {
        Time.timeScale = 0;//parar el tiempo
    }
    public void TimeScale1()
    {
        AudioListener.volume = 1f;//reativar el audio
        Time.timeScale = 1;//resumir el tiempo
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            ChangeState();
        }
        //modo de tiempo rápido con la tecla 'tabulador'
        if (Input.GetKeyDown("tab") && Time.timeScale == 1)
        {
            Time.timeScale = 3;
        }
    }
    //cuando presione la tecla 'esc', la pausa se activa
    public void Pause()
    {
        ChangeState();//y cambia el estado de pausa
    }
    //cambiando de estado:
    private void ChangeState()
    {
        Paused = !Paused;
        if (Paused)
        {
            //la pausa apagará el audio y detendrá el tiempo
            AudioListener.volume = 0f;
            Time.timeScale = 0;
            PauseMenu.SetActive(true); //muestra el menú de pausa (para reanudar o reiniciar la carrera)
        }
        else
        {
           // al reanudar se reactiva el audio y se reanuda el tiempo normal
            AudioListener.volume = 1f;
            Time.timeScale = 1;
            PauseMenu.SetActive(false); //apagar el menú de pausa
        }
    }
}


#endregion

#region UnfreezePos

public class UnfreezePos : MonoBehaviour
{
    Rigidbody m_Rigidbody;

    void Update()
    {
        m_Rigidbody = GetComponent<Rigidbody>();
        m_Rigidbody.constraints = RigidbodyConstraints.None;
    }
}

#endregion
// punto de control
#region Checkpoint

//este script se adjunta a todos los puntos de control de la carrera y mide la posición del coche en el punto de control
public class Checkpoint : MonoBehaviour
{
    private float nDistanceX, nDistanceY, nDistanceZ;
    private List<double> nDistChk = new List<double>();
    private int nCheckpointNumber, kPos;
    //NOTA IMPORTANTE: al agregar nuevos puntos de control, siga el esquema de nombres: Chk1, Chk2, ... Chk13, Chk14
    private void Start()
    {
        //a partir de aquí leemos el número del objeto del juego del punto de control donde se encuentra este script
        for (int i = 0; i < this.name.Length; i++)
        {
            if (this.name.Substring(i, 1) == "k")//todos los puntos de control tienen nombres como: Chk1, Chk2, Chk3
            {
                kPos = i + 1;//así que tomamos el número después del carácter k para saber qué punto de control es este
                break;
            }
        }

        if (this.name.Length != 3) { nCheckpointNumber = Convert.ToInt32(this.name.Substring(kPos, this.name.Length - kPos)); }

        nDistChk.Clear();//borrar todas las distancias utilizadas en carreras anteriores

        for (int i = 0; i <= BotSelector.nBots; i++)
        {
            nDistChk.Add(0);//agregue una verificación de medidor de distancia para cada bot que agregue a la carrera
        }
    }

    void Update()
    {
        for (int i = 0; i <= BotSelector.nBots; i++)
        {
            if (ChkManager.nChk[i] == nCheckpointNumber)
            {
               //a partir de aquí podemos obtener la distancia de la posición del coche a la posición del punto de control
                nDistanceZ = this.GetComponent<Transform>().localPosition.z - ChkManager.CarPosList[i].GetComponent<Transform>().position.z;
                nDistanceY = this.GetComponent<Transform>().localPosition.y - ChkManager.CarPosList[i].GetComponent<Transform>().position.y;
                nDistanceX = this.GetComponent<Transform>().localPosition.x - ChkManager.CarPosList[i].GetComponent<Transform>().position.x;
                nDistChk[i] = Math.Sqrt(Math.Pow(nDistanceX, 2) + Math.Pow(nDistanceY, 2) + Math.Pow(nDistanceZ, 2));
                ChkManager.nDistP[i] = nDistChk[i];//y enviamos la información al script ChkManager.cs (gestor de puntos de control)
                //el administrador de puntos de control comparará la distancia, los puntos de control pasados ​​y las vueltas realizadas de cada auto de la carrera para obtener el posicionamiento en tiempo real
            }
        }
    }
}

#endregion

#region ChkManager

public class ChkManager : MonoBehaviour
{
    //Etiqueta de interfaz de usuario para mostrar la posición del jugador o la posición del jugador 2 en modo de pantalla dividida
    public GameObject PositionDisplay;
    //Disparador de final de carrera (usado cuando el jugador completó todas las vueltas)
    public GameObject RaceFinishTrigger;
    //Actualizar las vueltas realizadas en la interfaz de usuario del juego
    public GameObject LapCounter;
    //Cuantas vueltas se han seleccionado para la carrera
    private int LapsSelected;
    private GameObject[] CarPosListGameObjects;
    //valores de jugador y objeto de juego de posición de coche
    public static List<int> nChk = new List<int>();
    public static List<int> nLapsP = new List<int>();
    public static List<double> nDistP = new List<double>();
    public static List<GameObject> UnsortedCarPosList = new List<GameObject>();
    public static List<GameObject> CarPosList = new List<GameObject>();
    public List<GameObject> PublicCarPosList = new List<GameObject>();
    public static List<double> scoreP = new List<double>();
    public static List<int> pNum = new List<int>();
    public static int posMax;
    bool added = false;

    //NOTA IMPORTANTE: si cambias el auto del jugador, recuerda tener un gameobject llamado CarPos
    //Si cambia o agrega autos de bots de IA, estos necesitan un objeto de juego llamado CarPosAI con un colisionador de cajas y IsTrigger marcado
    //Los autos AI deben tener su número al lado del nombre CarPosAI en el objeto del juego. (es decir: CarPosAI9, CarPosAI10, etc.)
    //Cada uno de estos objetos del juego necesita un colisionador de cajas con la opción IsTrigger marcada

    private GameObject[] UnparentChks;

    public void Start()
    {
        // borrar valores de carreras anteriores al iniciar una nueva carrera
        scoreP.Clear();
        pNum.Clear();
        nChk.Clear();
        nDistP.Clear();
        nLapsP.Clear();
        UnsortedCarPosList.Clear();
        CarPosList.Clear();
        PublicCarPosList.Clear();
        //cuando empieza la carrera:
        ChkTrigger.startDis = false;//la distancia no se mide porque nadie ha pasado los puntos de control todavía
        PositionDisplay.GetComponent<Text>().text = "--";//así que no mostraremos la posición del jugador hasta que active un punto de control

        CarPosListGameObjects = FindObjectsOfType(typeof(GameObject)) as GameObject[];
        foreach (GameObject go in CarPosListGameObjects)
        {
            if (go.name.Contains("CarPos"))
            {
                UnsortedCarPosList.Add(go);
            }
        }

        for (int i = 0; i < UnsortedCarPosList.Count; i++)
        {
            added = false;
            for (int j = 0; j < CarPosList.Count; j++)
            {
                if (UnsortedCarPosList[i].name.CompareTo(CarPosList[j].name) < 0)
                {
                    CarPosList.Insert(j, UnsortedCarPosList[i]);
                    added = true;
                    break;
                }
            }
            if (!added)
                CarPosList.Add(UnsortedCarPosList[i]);
        }

        for (int i = 0; i < UnsortedCarPosList.Count; i++)
        {
            added = false;
            for (int j = 0; j < PublicCarPosList.Count; j++)
            {
                if (UnsortedCarPosList[i].name.CompareTo(PublicCarPosList[j].name) < 0)
                {
                    PublicCarPosList.Insert(j, UnsortedCarPosList[i]);
                    added = true;
                    break;
                }
            }
            if (!added)
                PublicCarPosList.Add(UnsortedCarPosList[i]);
        }

        //aquí agregamos un punto de control, distancia, vueltas, puntaje y posición del número de jugador para todos los autos en la escena
        for (int i = 0; i <= BotSelector.nBots; i++) // Jugador 1 incluido
        {
            nChk.Add(0);
            nDistP.Add(0);
            nLapsP.Add(0);
            scoreP.Add(0);
            pNum.Add(i + 1); // Esto establece el número de jugadoras en la carrera
        }
        //unparent checkpoints gameobject para que podamos obtener valores de transformación precisos para compararlos más tarde
        UnparentChks = GameObject.FindGameObjectsWithTag("chk");
        foreach (GameObject go in UnparentChks)
        {
            go.transform.parent = null;
        }
    }

    public void Update()
    {
        // detecta cuantas vueltas ha seleccionado el jugador para la carrera
        LapsSelected = LapSelector.nLaps;

        // Comparación de puntuación final entre todas las jugadoras:
        for (int i = 0; i <= BotSelector.nBots; i++) // Jugador 1 incluido
        {
            scoreP[i] = nDistP[i] + (nChk[i] * 100) + (nLapsP[i] * 10000);
        }

        // Mostrar las posiciones de los jugadores 
        if (ChkTrigger.startDis)
        {
            posPlayer(1);
            PositionDisplay.GetComponent<Text>().text = (posMax) + CardinalPos(posMax) + " Place";
        }

       // Si la jugadora completa todas las vueltas seleccionadas
        if (LapsSelected < nLapsP[0])
        {
            RaceFinishTrigger.SetActive(true);// el final de la carrera se activará, finalizando la carrera
        }
        //muestra la cantidad de vueltas completadas en la interfaz de usuario del juego
        LapCounter.GetComponent<Text>().text = Convert.ToString(nLapsP[0]);
    }
    public string CardinalPos(int i)
    {
        //dependiendo de la posición de la carrera, la pantalla en el lienzo mostrará estas letras
        string s = "";
        switch (i)
        {
            case 1:
                s = "st";//es decir: 1ra (primera) posición
                break;
            case 2:
                s = "nd";//2do segundo)
                break;
            case 3:
                s = "rd";//3ro (tercero)
                break;
            default:
                s = "th";
                break;
        }
        return s;
    }
    //consigue la posición máxima comparando las puntuaciones de los coches
    public static void posPlayer(int nPlayer)
    {
        double max = 0;
        posMax = 1;

        for (int i = 0; i < scoreP.Count; i++)
        {
            if (scoreP[nPlayer - 1] < scoreP[i])
            {
                max = scoreP[i];
                posMax = posMax + 1;
            }
        }
    }
}

#endregion

#region ChkTrigger

public class ChkTrigger : MonoBehaviour
{
    //este script lleva la cuenta de los puntos de control y las vueltas pasadas de cada jugador en la carrera
    // y luego lo calcula como puntaje con la distancia desde el último punto de control pasado
    //al final se procesa la información en el script ChkManager (distancia, chks y vueltas pasadas)
    public static bool startDis;
    private int nCheckpointNumber, kPos, CurrentChk, NextChk;
    public int CarPosListNumber;

    private void Start()
    {
        if (transform.parent.name.Length == 6)//el nombre del número de un dígito tiene 6 caracteres (por ejemplo: AICar4)
        {
            CarPosListNumber = int.Parse(transform.parent.name.Substring(transform.parent.name.Length - 1));//obtener el último caracter (4)
        }
        if (transform.parent.name.Length == 7)//el nombre de los números de dos dígitos tiene 7 caracteres (por ejemplo: AICar17)
        {
            CarPosListNumber = int.Parse(transform.parent.name.Substring(transform.parent.name.Length - 2));// obtener los últimos 2 caracteres (17)
        }
        if (CarPosListNumber == 0)
        {
            gameObject.name = "CarPos" + CarPosListNumber;
        }
        else
        {
            if (transform.parent.name.Length == 6)//el nombre del número de un dígito tiene 9 caracteres (por ejemplo: CarPosAI4)
            {
                gameObject.name = "CarPosAI0" + CarPosListNumber;
            }
            if (transform.parent.name.Length == 7)//el nombre del número de un dígito tiene 9 caracteres (por ejemplo: CarPosAI4)
            {
                gameObject.name = "CarPosAI" + CarPosListNumber;
            }
        }
        CurrentChk = 0;
        NextChk = 1;
    }

    private void OnTriggerEnter(Collider other)
    {
        // La subcadena toma el último número de la Chk
        if (other.gameObject.name.Substring(0, 3) == "Chk")
        {
            ChkManager.nDistP[CarPosListNumber]/*la posición 0 en las matrices del administrador de chk representa al jugador 1*/  = 0;/*la posición 0 en las matrices del administrador de chk representa al jugador 1*/
            for (int i = 0; i < this.name.Length; i++)
            {
                if (other.gameObject.name.Substring(i, 1) == "k")
                {
                    kPos = i + 1;
                    break;
                }
            }
            //obtener el último carácter de la cadena que es el número del punto de control (es decir: "chk2", el último carácter es 2)
            nCheckpointNumber = Convert.ToInt32(other.gameObject.name.Substring(kPos, other.gameObject.name.Length - kPos));
            if (CurrentChk + 1 == nCheckpointNumber)
            {
                ChkManager.nChk[CarPosListNumber]/*la posición 0 en las matrices del administrador de chk representa al jugador 1*/ = nCheckpointNumber;
                CurrentChk += 1;
                NextChk += 1;

                if (nCheckpointNumber == 1)//si el próximo punto de control que tienes que pasar es el número 1
                {//eso significa que pasaste todos los puntos de control

                    startDis = true;
                    ChkManager.nLapsP[CarPosListNumber]/*la posición 0 en las matrices del administrador de chk representa al jugador 1*/ += 1;//y se agrega una vuelta al contador de vueltas
                    CurrentChk = 1;//y el punto de control actual será 1 (siendo 2 el próximo punto de control)
                    if (CarPosListNumber == 0)// Si trigchk se encuentra en la jugadora 1(femenino)
                    {
                        // el tiempo de vuelta se restablecerá a 0 para hacer uno nuevo
                        LapTimeManager.MinuteCount = 0;
                        LapTimeManager.SecondCount = 0;
                        LapTimeManager.MilliCount = 0;
                    }
                }
            }
            //si el próximo punto de control no existe, entonces llegaste al último punto de control del circuito
            if (GameObject.Find("Chk" + NextChk) == null)
            {
                //entonces el contador de puntos de control se reinicia y se prepara para recibir el primer punto de control nuevamente

                CurrentChk = 0;
                NextChk = 1;
            }
        }
    }
}

#endregion
//