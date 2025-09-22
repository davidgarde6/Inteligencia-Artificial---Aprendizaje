using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NavigationDJIA.World;
using QMind.Interfaces;
using UnityEngine;

namespace GrupoP
{
    public class QMindGrupoP : IQMind
    {
        private WorldInfo mundo; // INFORMACIÓN DEL MUNDO
        private Dictionary<QState, float[]> QTable; // QTABLA
        private string path;

        // FUNCIÓN PARA INICIALIZAR LOS DATOS
        public void Initialize(WorldInfo world)
        {
            path = Application.dataPath + "/Scripts/GrupoP/";   // RUTA AL ARCHIVO .CSV
            mundo = world;
            QTable = readCSV();
        }

        // FUNCIÓN PARA LEER EL CSV Y GUARDAR LOS DATOS EN EL DICCIONARIO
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


                    string mainPart = parts[0];
                    string valuesPart = string.Join(";", parts.Skip(1));

                    //SE ELIMINAN LOS PARÉNTESIS
                    mainPart = mainPart.Trim('(', ')');

                    // SE GUARDA EN UN ARRAY LOS VALORES DE LA PRIMERA PARTE OBTENIDA, DIVIDIÉNDOLA EN BOOLEANOS Y DISTANCIA Y DIRECCIÓN.
                    string[] mainPartValues = mainPart.Split(new[] { ")," }, StringSplitOptions.None);


                    string[] booleans = mainPartValues[0].Split(","); // SE ALMACENA EN UN ARRAY LOS VALORES DE LOS BOOLEANOS
                    string[] dists = mainPartValues[1].Split(","); // Y EN OTRO ARRAY LA DISTANCIA Y DIRECCIÓN

                    string[] values = valuesPart.Split(";");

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

        // FUNCIÓN PARA ELEGIR LA SIGUIENTE ACCIÓN DEL AGENTE
        public CellInfo GetNextStep(CellInfo agentposition, CellInfo otherposition)
        {
            QState estadoActual = QState.crearState(mundo, agentposition, otherposition);
            float[] valores = QTable[estadoActual];

            int maxIndiceValores = maxQ(valores); // OBTIENE EL ÍNDICE DEL VALOR CON MEJOR Q

            CellInfo newPos;
            if (maxIndiceValores == 0) // NORTE
            {
                newPos = mundo[agentposition.x, agentposition.y + 1];
            }
            else if (maxIndiceValores == 1) // SUR
            {
                newPos = mundo[agentposition.x, agentposition.y - 1];
            }
            else if (maxIndiceValores == 2) // ESTE
            {
                newPos = mundo[agentposition.x + 1, agentposition.y];
            }
            else // OESTE
            {
                newPos = mundo[agentposition.x - 1, agentposition.y];
            }

            return newPos;
        }

        // FUNCIÓN PARA OBTENER EL ÍNDICE DEL VALOR CON MEJOR Q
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
