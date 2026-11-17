using System.Collections.Generic;
using Gremio.Nucleo;
using UnityEngine;

// Rutina de un aventurero NPC: descansa, va al mostrador, sale a la misión, vuelve.
// shortcut: camina en línea recta y atraviesa muebles; usar NavMesh cuando el gremio tenga arte y obstáculos reales.
public class AventureroNpc : MonoBehaviour
{
    enum Estado { Ocio, AlMostrador, Esperando, ALaPuerta, EnMision, Volviendo }

    const float Velocidad = 2.5f;
    static readonly Vector3 Puerta = new Vector3(0, 1, -9);

    public Aventurero Datos;
    public Mision Mision;
    public List<AventureroNpc> Grupo; // compañeros de la mazmorra en curso, incluido este; null si va solo
    ArranqueGremio gremio;
    Estado estado;
    Vector3 destino;
    float espera;

    public void Iniciar(ArranqueGremio gremio, Aventurero datos)
    {
        this.gremio = gremio;
        Datos = datos;
        espera = Random.Range(2f, 8f);
    }

    // duracion cuenta desde que cruza la puerta; un grupo comparte la misma para volver junto.
    public void Partir(Mision mision, float duracion, List<AventureroNpc> grupo = null)
    {
        Mision = mision;
        Grupo = grupo;
        espera = duracion;
        Ir(Estado.ALaPuerta, Puerta);
    }

    // Camina hasta su lugar junto al mostrador y espera ahí a que el grupo parta o se disuelva.
    public void Esperar(Vector3 lugar) => Ir(Estado.Esperando, lugar);

    public void Descansar()
    {
        Vector2 lugar = Random.insideUnitCircle * 4f;
        Ir(Estado.Volviendo, new Vector3(lugar.x, 1, lugar.y - 4));
    }

    public void Regresar()
    {
        GetComponent<Renderer>().enabled = true;
        Descansar();
    }

    void Ir(Estado nuevo, Vector3 hacia) { estado = nuevo; destino = hacia; }

    void Update()
    {
        if (estado == Estado.Ocio || estado == Estado.EnMision)
        {
            espera -= Time.deltaTime;
            if (espera > 0) return;
            if (estado == Estado.Ocio) Ir(Estado.AlMostrador, new Vector3(Random.Range(-2f, 2f), 1, 5.5f));
            else
            {
                gremio.VolverDeMision(this); // con grupo, también hace regresar a los demás
                Regresar();
            }
            return;
        }

        // Esperando también camina: va a su lugar junto al mostrador y ahí se queda.
        transform.position = Vector3.MoveTowards(transform.position, destino, Velocidad * Time.deltaTime);
        if (transform.position != destino) return;

        switch (estado)
        {
            case Estado.AlMostrador:
                estado = Estado.Esperando;
                gremio.PedirMision(this); // decide: Partir, Descansar o Esperar con el grupo
                break;
            case Estado.ALaPuerta:
                GetComponent<Renderer>().enabled = false;
                estado = Estado.EnMision; // la espera ya la fijó Partir
                break;
            case Estado.Volviendo:
                estado = Estado.Ocio;
                espera = Random.Range(3f, 9f);
                break;
        }
    }
}
