using System.Collections.Generic;
using UnityEngine;

public class GAPlatformer2D : MonoBehaviour
{
    [Header("Escena")]
    public Transform startPoint;
    public Transform endPoint;
    public GameObject personajePrefab;
    public int numSaltos = 5;

    [Header("GA")]
    public int poblacionSize = 10;
    public float probMutacion = 0.2f;
    public int generaciones = 20;
    [Header("Visual")]
    public Gradient generationColors;

    private List<Individuo> poblacion = new List<Individuo>();
    private List<GameObject> visuales = new List<GameObject>();

    void Start()
    {
        InicializarPoblacion();
        StartCoroutine(CorrerGeneraciones());
    }

    // --- Definición de Individuo ---
    public class Individuo
    {
        public List<Vector2> saltos = new List<Vector2>();
        public float fitness;

        public Individuo(int numSaltos)
        {
            for (int i = 0; i < numSaltos; i++)
            {
                saltos.Add(new Vector2(Random.Range(-2f,2f), Random.Range(2f,5f)));
            }
        }
    }

    // --- Inicializar Población ---
    void InicializarPoblacion()
    {
        poblacion.Clear();
        foreach(var vis in visuales) Destroy(vis);
        visuales.Clear();

        for(int i = 0; i < poblacionSize; i++)
        {
            var ind = new Individuo(numSaltos);
            poblacion.Add(ind);

            var go = Instantiate(personajePrefab, startPoint.position, Quaternion.identity);
            visuales.Add(go);
            // Color inicial (generación 0)
            Color c0 = GetColorForGeneration(0);
            SetGameObjectColor(go, c0);
        }
    }

    // --- Ejecutar generaciones ---
    System.Collections.IEnumerator CorrerGeneraciones()
    {
        for(int gen = 0; gen < generaciones; gen++)
        {
            // Aplicar color de generación a todos los visuales antes de evaluar
            Color genColor = GetColorForGeneration(gen);
            for(int i=0;i<visuales.Count;i++)
            {
                if(visuales[i] != null)
                    SetGameObjectColor(visuales[i], genColor);
            }

            yield return StartCoroutine(EvaluarFitness());
            poblacion.Sort((a,b) => b.fitness.CompareTo(a.fitness));
            Debug.Log("Gen " + gen + " Mejor fitness: " + poblacion[0].fitness);
            Reproducir();
        }
        Debug.Log("GA terminado");
    }

    // Devuelve un color para la generación (usa Gradient si está seteado, otherwise HSV)
    Color GetColorForGeneration(int gen)
    {
        if(generaciones <= 0) return Color.white;
        float t = (generaciones <= 1) ? 0f : (gen / (float)(generaciones - 1));
        if(generationColors != null)
        {
            return generationColors.Evaluate(t);
        }
        // Fallback: HSV basado en índice de generación
        float hue = (gen % Mathf.Max(1, generaciones)) / (float)generaciones;
        return Color.HSVToRGB(hue, 0.8f, 1f);
    }

    // Intenta aplicar color al GameObject: busca SpriteRenderer o Renderer en el objeto o hijos
    void SetGameObjectColor(GameObject go, Color c)
    {
        if(go == null) return;
        // SpriteRenderer en el root
        var sr = go.GetComponent<SpriteRenderer>();
        if(sr != null)
        {
            sr.color = c;
            return;
        }
        // Renderer (3D) en el root
        var rend = go.GetComponent<Renderer>();
        if(rend != null && rend.material != null)
        {
            // Usar color si el material tiene _Color
            if(rend.material.HasProperty("_Color"))
                rend.material.color = c;
            return;
        }
        // Si no en root, buscar en hijos
        var childSr = go.GetComponentInChildren<SpriteRenderer>();
        if(childSr != null)
        {
            childSr.color = c;
            return;
        }
        var childRend = go.GetComponentInChildren<Renderer>();
        if(childRend != null && childRend.material != null)
        {
            if(childRend.material.HasProperty("_Color"))
                childRend.material.color = c;
        }
    }

    // --- Evaluar fitness ---
    System.Collections.IEnumerator EvaluarFitness()
    {
        for(int i=0; i<poblacionSize; i++)
        {
            var ind = poblacion[i];
            var go = visuales[i];
            Rigidbody2D rb = go.GetComponent<Rigidbody2D>();
            rb.position = startPoint.position;
            rb.linearVelocity = Vector2.zero;

            foreach(var salto in ind.saltos)
            {
                rb.AddForce(salto, ForceMode2D.Impulse);
                yield return new WaitForSeconds(0.3f);
            }

            float distancia = Vector2.Distance(go.transform.position, endPoint.position);
            ind.fitness = 100f - distancia;
            if(go.transform.position.y < 0) ind.fitness -= 50;
        }
    }

    // --- Reproducción ---
    void Reproducir()
    {
        int numPadres = poblacionSize / 2;
        List<Individuo> nuevaPoblacion = new List<Individuo>();

        for(int i=0; i<numPadres; i++) nuevaPoblacion.Add(poblacion[i]);

        while(nuevaPoblacion.Count < poblacionSize)
        {
            var padre1 = poblacion[Random.Range(0,numPadres)];
            var padre2 = poblacion[Random.Range(0,numPadres)];
            var hijo = Cruce(padre1,padre2);
            Mutar(hijo);
            nuevaPoblacion.Add(hijo);
        }

        poblacion = nuevaPoblacion;
    }

    // --- Cruce ---
    Individuo Cruce(Individuo padre1, Individuo padre2)
    {
        Individuo hijo = new Individuo(numSaltos);
        for(int i=0; i<numSaltos; i++)
        {
            hijo.saltos[i] = (Random.value > 0.5f) ? padre1.saltos[i] : padre2.saltos[i];
        }
        return hijo;
    }

    // --- Mutación ---
    void Mutar(Individuo ind)
    {
        for(int i=0; i<ind.saltos.Count; i++)
        {
            if(Random.value < probMutacion)
                ind.saltos[i] += new Vector2(Random.Range(-1f,1f), Random.Range(-1f,1f));
        }
    }
}
