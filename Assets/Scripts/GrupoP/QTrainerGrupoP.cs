using System.Collections.Generic;
using UnityEngine;
using QMind;
using QMind.Interfaces;
using NavigationDJIA.World;
using System;
using NavigationDJIA.Interfaces;
using System.Linq;
using System.IO;

namespace GrupoP
{
    public class QTTrainerGrupoP : IQMindTrainer
    {
        private WorldInfo mundoInfo;
        private INavigationAlgorithm astar;

        private float alpha;
        private float epsilon;
        private float gamma;

        private QState currentState;
        private Dictionary<QState, float[]> QTable;
        private string path = Application.dataPath + "/Scripts/GrupoP/";

        private bool nuevoEpisodio;

        public int CurrentEpisode { get; private set; }
        public int CurrentStep { get; private set; }
        public CellInfo AgentPosition { get; private set; }
        public CellInfo OtherPosition { get; private set; }
        public float Return { get; set; }
        public float ReturnAveraged { get; private set; }

        // VARIABLES PARA LAS RECOMPENSAS
        private float sumaRecompensa;
        private float numRecompensas;

        public event EventHandler OnEpisodeStarted;
        public event EventHandler OnEpisodeFinished;

        // MOVIMIENTO
        private string[] direcciones = { "Noroeste", "Norte", "Noreste", "Suroeste", "Sur", "Sureste", "Este", "Oeste" }; //  DIRECCIONES DEL ENEMIGO RESPECTO AL AGENTE

        private string[] acciones = { "Norte", "Sur", "Este", "Oeste" };    // ACCIONES DEL AGENTE


        private System.Random random;   // VALOR ALEATORIO
        private string accionActual;    // ACCIÓN REALIZADA

        // LISTA DE ACCIONES DEL AGENTE
        private List<string> listaPosiblesAcciones;

        // PRÓXIMA POSICIÓN DEL AGENTE
        private CellInfo proxPosAgente;


        // FUNCIÓN PARA INICIALIZAR LAS VARIABLES
        public void Initialize(QMindTrainerParams parametros, WorldInfo info, INavigationAlgorithm algoritmo)
        {
            // SE INICIALIZAN LOS EPISODIOS Y LOS PASOS A 1
            CurrentEpisode = 1;
            CurrentStep = 1;

            // SE INICIALIZAN LOS PARÁMETROS DEL ENTRENADOR
            alpha = parametros.alpha;
            epsilon = parametros.epsilon;
            gamma = parametros.gamma;

            // INFORMACIÓN DEL MUNDO
            mundoInfo = info;
            astar = algoritmo;
            astar.Initialize(mundoInfo);
            nuevoEpisodio = true;

            // SE CREA LA QTABLE
            QTable = new Dictionary<QState, float[]>();
            random = new System.Random();

            bool archivoEncontrado = File.Exists(path + "QTable.csv");
            if (archivoEncontrado) // SI EXISTE ESTE ARCHIVO,
            {
                QTable = readCSV(); // LO LEE
            }
            else // SI NO EXISTE
            {
                bool[][] arrayCombinaciones = crearArrayCombinaciones(); // SE CREA UN ARRAY DE DOS DIMENSIONES CON LAS POSIBLES CONBINACIONES DE ACCIONES
                QTable = rellenarTabla(arrayCombinaciones);
                writeCSV(); // SE ESCRIBE EN EL ARCHIVO CSV
            }

            // SE INICIALIZAN LAS RECOMPENSAS A 0
            sumaRecompensa = 0f;
            numRecompensas = 0f;
        }

        // FUNCIÓN PARA DEVOLVER UN ARRAY DE DOS DIMENSIONES CON TODAS LAS POSIBLES COMBINACIONES DE LAS DIRECCIONES DE MOVIMIENTO DEL AGENTE
        public bool[][] crearArrayCombinaciones()
        {
            List<bool[]> listaCombinacionesInicializacion = new List<bool[]>();
            bool[] posiblesValores = { false, true };
            foreach (bool a in posiblesValores)
            {
                foreach (bool b in posiblesValores)
                {
                    foreach (bool c in posiblesValores)
                    {
                        foreach (bool d in posiblesValores)
                        {
                            bool[] combinacion = { a, b, c, d };
                            listaCombinacionesInicializacion.Add(combinacion);
                        }
                    }
                }
            }
            bool[][] arrayCombinaciones = listaCombinacionesInicializacion.ToArray();
            return arrayCombinaciones;
        }


        /* FUNCIÓN PARA CREAR TODAS LAS POSIBLES ENTRADAS DEL DICCIONARIO, TENIENDO EN CUENTA LAS COMBINACIONES DE LOS BOOLEANOS (16), LAS ACCIONES POSIBLES DEL AGENTE (4) Y LAS
        DISCRETIZACIONES DE LA DISTANCIA MANHATTAN (4), OBTENIENDO 512 ENTRADAS PARA NUESTRO DICCIONARIO. */
        public Dictionary<QState, float[]> rellenarTabla(bool[][] arrayCombinaciones)
        {
            Dictionary<QState, float[]> diccionario = new Dictionary<QState, float[]>();
            for (int dm = 0; dm < acciones.Length; dm++)
            {
                foreach (string direccion in direcciones)
                {
                    foreach (bool[] combinacion in arrayCombinaciones)
                    {
                        float[] valores = calculoValores(combinacion);
                        QState nuevoEstado = new QState(combinacion[0], combinacion[1], combinacion[2], combinacion[3], dm,
                            direccion);
                        diccionario.Add(nuevoEstado, valores);
                    }
                }
            }
            return diccionario;
        }


        // FUNCIÓN PARA OBTENER LOS VALORES DE LA TABLA CONOCIENDO LOS BOOLEANOS DEL ESTADO
        public float[] calculoValores(bool[] combinacion)
        {
            float[] valores = new float[4];
            for (int i = 0; i < 4; i++)
            {
                if (combinacion[i] == true) // LO INICIALIZA A 0 EN CASO DE QUE SEA TRUE
                {
                    valores[i] = 0;
                }
                else // Y A -100 SI ES FALSE
                {
                    valores[i] = -100;
                }
            }
            return valores;
        }

        // FUNCIÓN PARA ESCRIBIR LOS DATOS ALMACENADOS EN EL DICCIONARIO EN EL ARCHIVO "QTable.csv"
        private void writeCSV()
        {
            File.Delete(path + "QTable.csv");
            string csvWrite = string.Join(Environment.NewLine, QTable.Select(d => $"{d.Key};{string.Join(";", d.Value)}"));
            File.WriteAllText(path + "QTable.csv", csvWrite);
        }

        // FUNCIÓN PARA LEER EL ARCHIVO "QTable.csv" Y DEVOLVER UN DICCIONARIO CON TODA SU INFORMACIÓN
        private Dictionary<QState, float[]> readCSV()
        {
            Dictionary<QState, float[]> table = new Dictionary<QState, float[]>();

            using (var reader = new StreamReader(path + "QTable.csv"))
            {
                QState clave;
                float[] valores;
                while (!reader.EndOfStream)
                {
                    string line = reader.ReadLine();
                    string[] parts = line.Split(";"); // SE SEPARA LA LÍNEA EN BOOLEANOS, DISTANCIA MANHATTAN, DIRECCIÓN Y EL RESTO DE VALORES

                    string mainPart = parts[0]; // SE GUARDA LA PRIMERA PARTE EN UN STRING
                    string valuesPart = string.Join(";", parts.Skip(1)); // Y LOS VALORES EN EL MISMO STRING

                    //SE ELIMINAN LOS PARÉNTESIS
                    mainPart = mainPart.Trim('(', ')');

                    // SE GUARDA EN UN ARRAY LOS VALORES DE LA PRIMERA PARTE OBTENIDA, DIVIDIÉNDOLA EN BOOLEANOS Y DISTANCIA Y DIRECCIÓN.
                    string[] mainPartValues = mainPart.Split(new[] { ")," }, StringSplitOptions.None);


                    string[] booleans = mainPartValues[0].Split(","); // SE ALMACENA EN UN ARRAY LOS VALORES DE LOS BOOLEANOS
                    string[] dists = mainPartValues[1].Split(","); // Y EN OTRO ARRAY LA DISTANCIA Y DIRECCIÓN

                    string[] values = valuesPart.Split(";"); // SE GUARDAN EN UN ARRAY LOS VALORES DE LA TABLA

                    // LA KEY DEL DICCIONARIO SERÁN LOS BOOLEANOS, LA DISTANCIA MANHATTAN Y LA DIRECCIÓN DEL ENEMIGO
                    clave = new QState(Convert.ToBoolean(booleans[0]), Convert.ToBoolean(booleans[1]), Convert.ToBoolean(booleans[2]), Convert.ToBoolean(booleans[3]), int.Parse(dists[0]), dists[1]);
                    valores = new float[4]; // ARRAY CON LOS VALORES

                    for (int i = 0; i < 4; i++)
                    {
                        valores[i] = float.Parse(values[i]);
                    }

                    table.Add(clave, valores); // SE AÑADEN EL ESTADO Y LOS VALORES AL DICCIONARIO
                }
            }

            return table;
        }

        // FUNCIÓN IMPLEMENTADA DE LA INTERFAZ "IQMindTrainer".
        // SE EJECUTA EN CADA PASO DE LA SIMULACIÓN Y COMPRUEBA SI SE PUEDE TERMINAR UN EPISODIO. SI NO SE PUEDE, LLAMA A LA FUNCIÓN ENCARGADA DE EJECUTAR UN PASO
        public void DoStep(bool train)
        {
            if (nuevoEpisodio) // SI ES EL COMIENZO DE UN EPISODIO,
            {
                currentState = seleccionarAleatorio();  // SE SELECCIONA UN ESTADO ALEATORIO PARA COMENZAR
                OnEpisodeStarted?.Invoke(this, null);
                nuevoEpisodio = false;
            }
            else // DE LO CONTRARIO,
            {
                bool finEpisodio = finalizarEpisodio();
                if (finEpisodio) // COMPROBAMOS SI HAY QUE FINALIZAR EL EPISODIO
                {
                    CurrentEpisode++;
                    CurrentStep = 0;
                    nuevoEpisodio = true;
                    OnEpisodeFinished?.Invoke(this, null);
                }
                else // Y SI NO, AVANZAMOS UN PASO EN LA SIMULACIÓN
                {
                    AvanzarStep();
                }
            }

        }

        // FUNCIÓN ENCARGADA DE ELEGIR UN ESTADO ALEATORIO PARA EL COMIENZO DE UN EPISODIO
        public QState seleccionarAleatorio()
        {
            // SELECCIÓN DE POSICIONES INICIALES TANTO PARA EL AGENTE, COMO PARA EL ENEMIGO
            bool seleccionado = false;
            CellInfo posAgenteAleatorio = mundoInfo.RandomCell();
            CellInfo posEnemigoAleatorio = mundoInfo.RandomCell();
            while (!seleccionado)
            {
                posAgenteAleatorio = mundoInfo.RandomCell();
                posEnemigoAleatorio = mundoInfo.RandomCell();
                if (posAgenteAleatorio.Walkable && posEnemigoAleatorio.Walkable &&
                    posAgenteAleatorio != posEnemigoAleatorio)
                {
                    seleccionado = true;
                    AgentPosition = posAgenteAleatorio;
                    OtherPosition = posEnemigoAleatorio;
                }
            }

            // SE CREA UN ESTADO INICIAL CON LAS POSICIONES ELEGIDAS
            QState estadoAleatorio = QState.crearState(mundoInfo, AgentPosition, OtherPosition);
            return estadoAleatorio;
        }

        // FUNCIÓN QUE INDICA QUE HA FINALIZADO UN EPISODIO
        public bool finalizarEpisodio()
        {
            if (AgentPosition.Walkable)
            {
                if (AgentPosition != OtherPosition)
                {
                    return false;
                }
            }
            return true;
        }


        // FUNCIÓN QUE, DADA UNA ACCIÓN, DEVUELVE SU ÍNDICE EN EL ARRAY DE ACCIONES
        public int getIndiceAccion(string accion)
        {
            for (int i = 0; i < acciones.Length; i++) // SE RECORRE EL ARRAY DE ACCIONES COMPARÁNDOLO CON LA ACCIÓN REALIZADA
            {
                if (acciones[i] == accion)
                {
                    return i; // DEVUELVE SU ÍNDICE
                }
            }

            return -1; // SI NO SE HA ENCONTRADO LA ACCIÓN, DEVUELVE -1
        }

        // FUNCIÓN PARA OPTENER UNA NUEVA POSICIÓN CONOCIENDO LA ACCIÓN A REALIZAR
        public CellInfo getNewPosition(string accion)
        {
            CellInfo newPos;

            if (accion == acciones[0])  // NORTE
            {
                newPos = mundoInfo[AgentPosition.x, AgentPosition.y + 1];
            }
            else if (accion == acciones[1]) // SUR
            {
                newPos = mundoInfo[AgentPosition.x, AgentPosition.y - 1];
            }
            else if (accion == acciones[2]) // ESTE
            {
                newPos = mundoInfo[AgentPosition.x + 1, AgentPosition.y];
            }
            else    // OESTE
            {
                newPos = mundoInfo[AgentPosition.x - 1, AgentPosition.y];
            }

            return newPos;
        }


        // FUNCIÓN PARA AVANZAR UN PASO EN LA SIMULACIÓN
        public void AvanzarStep()
        {
            accionActual = seleccionarAccion(epsilon, currentState); // SELECCIONA LA ACCIÓN A REALIZAR
                                                                     // SE ACTUALIZA LA POSICIÓN EN FUNCIÓN DE LA ACCIÓN
            int indiceActulizar = getIndiceAccion(accionActual);
            AgentPosition = getNewPosition(accionActual);

            // SE OBTIENE EL CAMINO DEL ENEMIGO HACIA EL AGENTE UTILIZANDO EL ALGORITMO DE NAVEGACIÓN
            CellInfo[] caminoEnemigo = astar.GetPath(OtherPosition, AgentPosition, 3);
            float[] valoresActualizar = QTable[currentState];

            if (caminoEnemigo != null && caminoEnemigo.Length > 0)
            {
                OtherPosition = caminoEnemigo[0]; // SE ACTUALIZA LA POSICIÓN DEL ENEMIGO

                // SE ACTUALIZA EL VALOR DE LA TABLA Q
                valoresActualizar[indiceActulizar] = ActualizarValorQ(accionActual, currentState, OtherPosition);
                QTable[currentState] = valoresActualizar;
            }

            writeCSV(); // SE ACTUALIZA EL ARCHIVO CSV CON LOS NUEVOS VALORES
            currentState = QState.crearState(mundoInfo, AgentPosition, OtherPosition); // SE CREA UN NUEVO ESTADO CON LAS POSICIONES DEL AGENTE Y EL ENEMIGO
            CurrentStep++;  // AVANZA EL STEP
        }


        // FUNCIÓN PARA ACTUALIZAR LA TABLAQ
        public float ActualizarValorQ(string accion, QState estadoActual, CellInfo proxPosEnemigo)
        {

            proxPosAgente = getNewPosition(accion);

            // SE CREA UN ESTADO CON LA PRÓXIMA ACCIÓN DEL AGENTE Y LA PRÓXIMA POSICIÓN DEL ENEMIGO
            QState proxEstado = QState.crearState(mundoInfo, proxPosAgente, proxPosEnemigo);

            // SE CALCULA LA RECOMPENSA
            int recompensa = calcularRecompensa(AgentPosition, proxPosAgente, OtherPosition, estadoActual, proxEstado);

            // SE OBTIENEN LOS VALORES DEL ESTADO ACTUAL
            float[] valoresActuales = QTable[estadoActual];

            // SE OBTIENE EL ÍNDICE DE LA ACCIÓN ELEGIDA
            int indice = getIndiceAccion(accion);

            // SE OBTIENEN LOS VALORES DEL PRÓXIMO ESTADO
            float[] proxValores = QTable[proxEstado];
            int maxIndice = maxQ(proxValores);  // ÍNDICE DEL MEJOR VALOR DEL PRÓXIMO ESTADO

            // SE CALCULA Y SE DEVUELVE EL NUEVO VALOR
            float nuevoValor = (1 - alpha) * valoresActuales[indice] + alpha * (recompensa + gamma * proxValores[maxIndice]);
            return nuevoValor;
        }

        // FUNCIÓN PARA EL CÁLCULO DE LA RECOMPENSA DEL AGENTE
        public int calcularRecompensa(CellInfo AgentPosition, CellInfo nextAgentPosition, CellInfo OtherPosition, QState estadoActual, QState proxEstado)
        {
            int recompensa = 0;
            if (finalizarEpisodio()) // SI SE HA DE FINALIZAR EL EPISODIO, RECIBE UNA RECOMPENSA NEGATIVA

            {
                recompensa = -60;
            }
            else
            {
                if (direccionOpuestaX(AgentPosition, nextAgentPosition, OtherPosition) || direccionOpuestaY(AgentPosition, nextAgentPosition, OtherPosition)) // Si el agente se mueve en direccion contraria en el eje x o y al enemigo se le da una recompensa muy positiva
                {
                    recompensa = 75;
                }
                else
                {
                    if (estadoActual.distanciaManhattanDisc > proxEstado.distanciaManhattanDisc) // SI EL AGENTE SE MUEVE EN DIRECCIÓN CONTRARIA, RECIBE UNA RECOMPENSA POSITIVA
                    {
                        recompensa = -30;
                    }
                    else if (estadoActual.distanciaManhattanDisc < proxEstado.distanciaManhattanDisc) // SI EL ENEMIGO SE ACERCA AL AGENTE, RECIBE UNA RECOMPENSA NEGATIVA

                    {
                        recompensa = 35;
                    }
                    else // SI LA DISTANCIA ENTRE AMBOS SE MANTIENE, LA RECOMPENSA ES 0
                    {
                        recompensa = 0;
                    }
                }
            }

            numRecompensas++;
            sumaRecompensa += recompensa;
            Return = recompensa;
            ReturnAveraged = (sumaRecompensa / numRecompensas);

            return recompensa;
        }

        // FUNCIÓN PARA COMPROBAR SI EL AGENTE Y EL ENEMIGO SE MUEVEN EN DIRECCIONES OPUESTAS DEL EJE X
        public bool direccionOpuestaX(CellInfo AgentPosition, CellInfo nextAgentPosition, CellInfo OtherPosition)
        {
            bool direccionOpuesta = false;
            if (OtherPosition.x - AgentPosition.x < 0 && nextAgentPosition.x - AgentPosition.x > 0)
            {
                direccionOpuesta = true;
            }

            if (OtherPosition.x - AgentPosition.x > 0 && nextAgentPosition.x - AgentPosition.x < 0)
            {
                direccionOpuesta = true;
            }

            return direccionOpuesta;
        }

        // FUNCIÓN PARA COMPROBAR SI EL AGENTE Y EL ENEMIGO SE MUEVEN EN DIRECCIONES OPUESTAS DEL EJE Y
        public bool direccionOpuestaY(CellInfo AgentPosition, CellInfo nextAgentPosition, CellInfo OtherPosition)
        {
            bool direccionOpuesta = false;
            if (OtherPosition.y - AgentPosition.y < 0 && nextAgentPosition.y - AgentPosition.y > 0)
            {
                direccionOpuesta = true;
            }

            if (OtherPosition.y - AgentPosition.y > 0 && nextAgentPosition.y - AgentPosition.y < 0)
            {
                direccionOpuesta = true;
            }

            return direccionOpuesta;
        }

        // FUNCIÓN QUE ELIGE UNA ACCIÓN EN FUNCIÓN DEL ESTADO Y EL VALOR EPSILON
        public string seleccionarAccion(float eps, QState estado)
        {
            List<string> accionesPosibles = new List<string>(); //Lista para almacenar las posibles acciones del estado
            float[] valores = QTable[estado];

            // SE GUARDAN EN LA LISTA LAS POSIBLES ACCIONES SIEMPRE QUE EL VALOR DE LA TABLA NO SEA -100
            for (int i = 0; i < valores.Length; i++)
            {
                if (valores[i] != -100)
                {
                    accionesPosibles.Add(acciones[i]);
                }
            }

            int rand = random.Next(1);
            if (rand <= epsilon)
            {
                if (accionesPosibles.Count > 1)
                {
                    int indiceAleatorio = random.Next(accionesPosibles.Count);

                    string accionDevolver = accionesPosibles[indiceAleatorio];
                    return accionDevolver; // DEVUELVE UNA ACCIÓN ALEATORIA
                }
                else { return accionesPosibles[0]; }
            }

            int maxIndex = maxQ(valores);
            return acciones[maxIndex]; // ACCIÓN CON MAYOR VALOR Q
        }

        // FUNCIÓN PARA OPTENER EL ÍNDICE DEL VALOR CON MAYOR Q DE UN ESTADO CONCRETO
        public int maxQ(float[] valores)
        {
            int index = -1;
            float value = -999;
            for (int i = 0; i < valores.Length; i++)
            {
                if (valores[i] > value)
                {
                    index = i;
                    value = valores[i];
                }
            }
            return index;
        }
    }
}


