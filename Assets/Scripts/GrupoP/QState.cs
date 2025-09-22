using System;
using System.Collections;
using System.Collections.Generic;
using NavigationDJIA.World;
using UnityEngine;

namespace GrupoP
{
    public class QState
    {
        // BOOLEANOS PARA SABER SI LAS CASILLAS QUE RODEAN AL AGENTE SE PUEDEN VISITAR
        private bool norte;
        private bool sur;
        private bool este;
        private bool oeste;

        // DISTANCIA MANHATTAN DEL AGENTE AL ENEMIGO
        public int distanciaManhattanDisc;

        // STRING QUE INDICA LA DIRECCIÓN DEL ENEMIGO RESPECTO AL AGENTE
        private string direccionEnemigo;


        // CONSTRUCTOR
        public QState(bool nToSet, bool sToSet, bool eToSet, bool oToSet, int distToSet, string dirToSet)
        {
            norte = nToSet;
            sur = sToSet;
            este = eToSet;
            oeste = oToSet;

            distanciaManhattanDisc = distToSet;
            direccionEnemigo = dirToSet;
        }

        // FUNCIÓN PARA CREAR UN ESTADO CONOCIENDO LA INFORMACIÓN DEL MUNDO Y LAS POSICIONES DEL AGENTE Y DEL ENEMIGO
        public static QState crearState(WorldInfo mundo, CellInfo agente, CellInfo enemigo)
        {
            // SE OBTIENE SI LAS CASILLAS DE ALREDEDOR SE PUEDEN CAMINAR
            bool norteCaminable = (mundo[agente.x, agente.y + 1]).Walkable;
            bool esteCaminable = (mundo[agente.x + 1, agente.y]).Walkable;
            bool surCaminable = (mundo[agente.x, agente.y - 1]).Walkable;
            bool oesteCaminable = (mundo[agente.x - 1, agente.y]).Walkable;

            int distM = calculoManhattan(agente, enemigo);  // CÁLCULO DE LA DISTANCIA MANHATTAN
            string dir = calculoDireccionEnemigo(agente, enemigo);  // CÁLCULO DE LA DIRECCIÓN DEL ENEMIGO RESPECTO AL AGENTE

            QState estadoNuevo =
                new QState(norteCaminable, surCaminable, esteCaminable, oesteCaminable, distM, dir);
            return estadoNuevo;
        }

        // FUNCIÓN QUE CALCULA LA DISTANCIA MANHATTAN Y LA DISCRETIZA
        public static int calculoManhattan(CellInfo n1, CellInfo n2)
        {
            int dist;
            int manhattanDisc;

            dist = Math.Abs(n1.x - n2.x) + Math.Abs(n1.y - n2.y); // CÁLCULO DE LA DISTANCIA MANHATTAN


            // DISCRETIZACIÓN DE LA DISTANCIA MANHATTAN EN LOS SIGUIENTES RANGOS: (0-10), (10-20), (20-30), (>30)
            if (dist >= 0 && dist <= 1)
            {
                manhattanDisc = 0;
            }
            else if (dist > 1 && dist <= 2)
            {
                manhattanDisc = 1;
            }
            else if (dist > 2 && dist <= 3)
            {
                manhattanDisc = 2;
            }
            else
            {
                manhattanDisc = 3;
            }

            return manhattanDisc;
        }

        // FUNCIÓN PARA CALCULAR LA DIRECCIÓN DEL ENEMIGO RESPECTO AL AGENTE
        public static string calculoDireccionEnemigo(CellInfo agente, CellInfo enemigo)
        {
            string direccion;

            if (enemigo.y > agente.y)// SI EL ENEMIGO ESTÁ ENCIMA DEL AGENTE,
            {
                if (enemigo.x > agente.x) // Y A LA DERECHA.
                {
                    direccion = "Noreste";
                }
                else if (enemigo.x == agente.x) // O EN LA MISMA COORDENADA X
                {
                    direccion = "Norte";
                }
                else // O A LA IZQUIERDA
                {
                    direccion = "Noroeste";
                }
            }
            else if (enemigo.y < agente.y) // SI EL ENEMIGO ESTÁ DEBAJO DEL AGENTE
            {
                if (enemigo.x > agente.x) // Y A LA DERECHA
                {
                    direccion = "Sureste";
                }
                else if (enemigo.x == agente.x) // O EN LA MISMA COORDENADA X
                {
                    direccion = "Sur";
                }
                else // O A LA IZQUIERDA
                {
                    direccion = "Suroeste";
                }
            }
            else // SI EL ENEMIGO ESTÁ A LA MISMA ALTURA QUE EL AGENTE
            {
                if (enemigo.x > agente.x)  // SI EL ENEMIGO ESTÁ A LA DERECHA
                {
                    direccion = "Este";
                }
                else // EL ENEMIGO SE ENCUENTRA A LA IZQUIERDA
                {
                    direccion = "Oeste";
                }

            }

            return direccion;
        }

        // METODO ToString PARA MOSTRAR EL ESTADO POR CONSOLA SI FUERA NECESARIO
        public override string ToString()
        {
            return $"(({norte},{sur},{este},{oeste}),{distanciaManhattanDisc},{direccionEnemigo})";
        }

        // MÉTODO PARA PODER USAR LOS ESTADOS COMO KEYS DE LA QTABLE
        public override int GetHashCode()
        {
            int hash = 17;
            hash = hash * 23 + norte.GetHashCode();
            hash = hash * 23 + sur.GetHashCode();
            hash = hash * 23 + este.GetHashCode();
            hash = hash * 23 + oeste.GetHashCode();
            hash = hash * 23 + distanciaManhattanDisc.GetHashCode();
            hash = hash * 23 + direccionEnemigo.GetHashCode();
            return hash;
        }

        // MÉTODO EQUALS PARA LA COMPARACIÓN DE ESTADOS
        public override bool Equals(object obj)
        {
            if (obj is QState state)
            {
                return norte == state.norte && sur == state.sur &&
                       este == state.este && oeste == state.oeste &&
                       distanciaManhattanDisc == state.distanciaManhattanDisc &&
                       direccionEnemigo == state.direccionEnemigo;
            }
            return false;
        }
    }

}