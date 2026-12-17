# AnythingLLM RAG Client

Aplicación de escritorio para preguntar a tus propios documentos con un modelo de lenguaje local. Se conecta a [AnythingLLM](https://anythingllm.com/), que guarda los documentos y busca en ellos. La aplicación muestra la respuesta y los fragmentos de los documentos de los que sale.

![Dos preguntas respondidas con los documentos del workspace y los fragmentos usados](docs/captura-app.jpg)

*Los documentos de la captura son de ejemplo.*

**Tecnologías:** C#, .NET 10, .NET MAUI, MVVM (CommunityToolkit.Mvvm), API REST de AnythingLLM, LM Studio y xUnit.

## Qué hace

1. **Workspaces.** Crea y borra espacios de trabajo. Cada uno tiene sus documentos y su configuración.
2. **Documentos.** Sube PDF, TXT, CSV, DOCX y los demás formatos que admite AnythingLLM. Los trocea y los guarda en su base de datos de vectores.
3. **Dos modos de pregunta.**
   - **Chat:** recuerda los mensajes anteriores.
   - **Query:** cada pregunta va aparte y solo se responde con los documentos.
4. **Trazabilidad.** En el panel de la derecha salen los fragmentos usados en la última respuesta: de qué documento vienen y su puntuación de parecido.
5. **Ajustes del workspace.** Cambia las instrucciones del asistente (system prompt) y cuántos fragmentos se usan para responder (Top N).

## Cómo funciona

```mermaid
flowchart LR
    U[Aplicación MAUI] -->|API REST con clave| A[AnythingLLM]
    A -->|busca fragmentos| V[(Base de vectores)]
    A -->|pregunta + fragmentos| L[LM Studio<br/>Llama 3.1 8B]
    L -->|respuesta| A
    A -->|respuesta + fuentes| U
```

- **Todo en local.** Los documentos y el modelo se quedan en tu ordenador; no se envía nada a servicios externos.
- **Sin claves en el código.** La dirección y la clave de la API se escriben en la propia aplicación. La clave se guarda con el almacenamiento seguro de Windows.
- **Errores claros.** Si AnythingLLM está apagado o la clave no vale, la aplicación lo explica en lugar de fallar.
- **Lógica separada de la pantalla.** El cliente de la API está en una biblioteca aparte (`AnythingLLM_RAG.Core`) que se prueba sin abrir la aplicación.

## Instalación

Necesitas Windows, el [SDK de .NET 10](https://dotnet.microsoft.com/download), [AnythingLLM Desktop](https://anythingllm.com/desktop) y un modelo de lenguaje. Yo uso [LM Studio](https://lmstudio.ai/) con `meta-llama-3.1-8b-instruct`, pero vale cualquier proveedor que admita AnythingLLM.

1. En AnythingLLM, ve a **Ajustes → Herramientas → API Keys** y crea una clave.
2. Instala la carga de trabajo de MAUI y abre la aplicación:

```powershell
git clone https://github.com/robertosgdz/AnythingLLM_RAG_MAUI.git
cd AnythingLLM_RAG_MAUI
dotnet workload install maui-windows
dotnet run --project AnythingLLM_RAG_MAUI
```

3. En el apartado **Conexión**, abajo a la izquierda, pega la clave y pulsa **Guardar y conectar**. La dirección por defecto es `http://localhost:3001/api`.

## Pruebas

```powershell
dotnet test AnythingLLM_RAG.Tests
```

Las pruebas usan un servidor falso, así que no necesitan AnythingLLM encendido. Comprueban las llamadas a la API, la lectura de las respuestas y los mensajes de error. GitHub Actions las ejecuta en cada cambio y además compila la aplicación en Windows.

## Estructura

| Carpeta | Contenido |
|---|---|
| `AnythingLLM_RAG.Core` | Cliente de la API de AnythingLLM y modelos |
| `AnythingLLM_RAG.Tests` | Pruebas del cliente con xUnit |
| `AnythingLLM_RAG_MAUI/Views` | Pantalla principal |
| `AnythingLLM_RAG_MAUI/ViewModels` | Lo que hace la pantalla |
| `AnythingLLM_RAG_MAUI/Services` | Dirección y clave de la conexión |

## Limitaciones

- Solo funciona en Windows.
- Depende de AnythingLLM Desktop encendido en el mismo ordenador, o accesible por red.
- La calidad de las respuestas depende del modelo. Con uno pequeño como Llama 3.1 8B a veces responde de forma incompleta.
- Las respuestas llegan completas, no palabra a palabra.
