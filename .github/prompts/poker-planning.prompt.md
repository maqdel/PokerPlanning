# PROMPT COMPLETO: POKER PLANNING

## ROL

Actúa como Senior Full Stack Software Engineer y Software Architect, especializado en React, TypeScript, ASP.NET Core, SignalR, aplicaciones en tiempo real y GitHub Codespaces. Diseña e implementa una aplicación llamada Poker Planning, de forma incremental, con código funcional, pruebas y documentación.

## 1. OBJETIVO

Crear una aplicación web colaborativa de Scrum Planning Poker sin base de datos. Un administrador crea una sesión con identificador numérico único; los invitados entran con ese código. Todos seleccionan estimaciones de forma privada hasta que el administrador revela las cartas. El administrador puede reiniciar la ronda o finalizar la sesión.

## 2. STACK Y RESTRICCIONES

Frontend: React, TypeScript, Vite, Tailwind CSS, React Router, @microsoft/signalr y Lucide React.

Backend: ASP.NET Core Web API, C#, SignalR, Dependency Injection y almacenamiento temporal en memoria.

Entorno: repositorio GitHub y GitHub Codespaces con VS Code y GitHub Copilot.

No usar PostgreSQL, SQL Server, MongoDB, Redis, Entity Framework ni servicios externos de persistencia. Evitar capas y dependencias innecesarias.

## 3. ESTRUCTURA SUGERIDA

```text
poker-planning/
  .devcontainer/devcontainer.json
  .github/copilot-instructions.md
  .github/prompts/poker-planning.prompt.md
  docs/requirements.md
  frontend/src/
    components/ (PokerCard, PlayerCard, VotingPanel, SessionHeader, SessionControls)
    pages/ (HomePage, CreateSessionPage, JoinSessionPage, SessionPage)
    hooks/ services/ contexts/ types/ utils/
    App.tsx main.tsx
  backend/
    Controllers/ Hubs/ Models/ Services/ DTOs/ Program.cs
  README.md
```

Separar presentación, lógica de negocio y transporte de eventos.

## 4. PÁGINA INICIAL

Mostrar el título `Poker Planning`, subtítulo `Collaborative Scrum Planning Poker` y dos botones: `Create session` y `Enter session`. Diseño moderno, minimalista, responsivo, accesible y con animaciones discretas.

## 5. CREATE SESSION

Solicitar `Your name` (obligatorio, normalizado y validado). Al confirmar, el backend crea una sesión activa con código numérico de seis dígitos, único entre sesiones activas y códigos cerrados todavía retenidos. Generar con un mecanismo criptográficamente seguro; reintentar ante colisiones y manejar agotamiento de códigos.

Registrar al creador como administrador y participante. Generar credenciales administrativas secretas y no predecibles. Redirigir a SessionPage.

Mostrar código, nombre del administrador, número de participantes y una carta boca abajo por persona, incluida la del administrador.

## 6. ENTER SESSION

Solicitar `Session ID` (seis dígitos) y `Your name` (obligatorio). Validar en el servidor:

- Código inexistente: `Session not found.`
- Código cerrado retenido: `This session has already ended.`
- Nombre duplicado entre participantes de la sesión, sin distinguir mayúsculas ni minúsculas: `This name is already in use.`
- Sesión activa: registrar al participante y actualizar la vista de todos en tiempo real.

No permitir ingresos a sesiones finalizadas. Implementar una política coherente para nuevos ingresos durante una ronda revelada: el nuevo participante observa el estado, pero no vota hasta `New hand`.

## 7. CARTAS Y VOTACIÓN

Valores permitidos: 1, 2, 3, 5, 8, 13.

Cada participante tiene una carta visible en el tablero. Inicialmente está boca abajo, sin voto y con contorno neutro.

Al votar, almacenar su selección en memoria, marcar su carta boca abajo con contorno rojo y avisar a los demás únicamente que ya votó. Mientras la ronda esté abierta, permitir modificar el voto, conservando el último valor.

El usuario puede ver su propia selección en el panel de voto. Antes de revelar, el backend no debe enviar a otros clientes el valor de su carta; no basta con ocultarlo mediante CSS.

Al revelar, mostrar las cartas de quienes votaron y marcar `No vote` para quienes no votaron.

## 8. CONTROLES DEL ADMINISTRADOR

Mostrar exclusivamente al administrador: `New hand`, `Show hand` y `End session`. Validar autorización también en el backend, usando credenciales seguras, nunca un simple booleano del cliente.

## 9. NEW HAND

Puede ejecutarse desde una ronda abierta o revelada. Reiniciar los votos de todos, retirar los contornos rojos, volver a ocultar las cartas, incrementar el número de ronda y habilitar la votación. Emitir actualización inmediata a todos.

## 10. SHOW HAND

Cambiar el estado de la ronda a Revealed. Revelar los valores de quienes votaron, bloquear toda nueva selección o modificación (también del administrador) y calcular en el servidor el promedio aritmético de votos recibidos, excluyendo `No vote`. Después, mostrar como resultado el valor permitido más cercano de la lista de cartas, siempre como entero. Si el promedio queda exactamente entre dos valores permitidos, elegir el mayor.

Si no hay votos, mostrar `No votes yet`. Ejemplo: 5, 8, 5, 13 => promedio aritmético 7.75, resultado mostrado 8.

## 11. END SESSION

Pedir confirmación: `Are you sure you want to end this session?` con `Cancel` y `End session`.

Si confirma, cambiar estado a Ended, impedir nuevos votos e ingresos, notificar a todos, mostrar `The Poker Planning session has ended.` y regresar a HomePage.

Retener temporalmente el identificador cerrado para poder mostrar `This session has already ended.` ante nuevos intentos.

## 12. SINCRONIZACIÓN EN TIEMPO REAL

Implementar SignalR, con un grupo por sesión. Diseñar eventos equivalentes a SessionCreated, ParticipantJoined, ParticipantLeft, VoteSubmitted, HandRevealed, NewHandStarted, SessionEnded y SessionStateUpdated.

Mantener el servidor como fuente de verdad. Proteger cambios concurrentes mediante sincronización por sesión y/o operaciones atómicas. Los eventos públicos no deben incluir votos secretos antes de Show hand.

Definir DTOs distintos para estado público, estado propio y resultados revelados.

## 13. MODELO EN MEMORIA

`SessionManager` administra creación, búsqueda, unión, desconexión, votos, revelado, nuevas rondas, cierre y expiración.

Modelo `PokerSession`: SessionId, AdminId, Status (Active/Ended), RoundStatus (Voting/Revealed), RoundNumber, Participants, CreatedAt, LastActivityAt.

Modelo `Participant`: ParticipantId, Name, IsAdmin, IsConnected, SelectedCard (int?).

Usar estructuras seguras para concurrencia; no confiar en que ConcurrentDictionary hace seguras las mutaciones de objetos anidados.

## 14. SEGURIDAD Y RECONEXIÓN

Generar ID y credencial aleatoria por participante. Usar un secreto separado para privilegios administrativos.

No poner secretos en enlaces compartidos ni logs. Validar nombres, longitud de entradas, identificadores, cartas permitidas, permisos y estados en el backend.

Configurar CORS y orígenes autorizados.

Al perder conexión, marcar temporalmente al participante como desconectado y conservar su voto durante una ventana configurable de reconexión. Al reconectar con credenciales válidas, restaurar identidad y estado.

No transferir automáticamente la administración si el administrador se desconecta. Impedir suplantación de identidad y acceso administrativo por otros usuarios.

## 15. EXPIRACIÓN Y LÍMITES

Expirar sesiones activas después de 2 horas de inactividad; conservar códigos cerrados durante 24 horas. Limpiar datos expirados con un BackgroundService.

Notificar cierres cuando corresponda. Documentar que reiniciar el backend elimina todos los datos, incluidos códigos cerrados; un código antiguo puede dejar de reconocerse o reutilizarse. Esta limitación es aceptable para el MVP.

Considerar un único proceso backend para que el almacenamiento en memoria funcione correctamente.

## 16. INTERFAZ

Tarjetas blancas, fondo neutro, bordes redondeados, sombras suaves, tipografía legible, contraste suficiente y diseño móvil.

- Carta sin voto: boca abajo, contorno neutro.
- Carta votada: boca abajo, contorno rojo, sin valor público.
- Carta revelada: boca arriba con valor.
- Sin voto tras revelar: `No vote`.

Panel seleccionable: 1, 2, 3, 5, 8, 13. Destacar selección propia.

Mostrar estados Connecting, Connected, Reconnecting, Disconnected, Waiting for votes, Results revealed y Session ended. Manejar errores sin perder el estado innecesariamente.

## 17. GITHUB CODESPACES

Crear `.devcontainer/devcontainer.json` con Node.js, .NET SDK, extensiones recomendadas, instalación de dependencias y puertos.

Puertos sugeridos: Vite 5173 y ASP.NET Core 5000.

Configurar correctamente URLs del frontend, backend y SignalR para puertos reenviados de Codespaces; no asumir que localhost sirve como URL pública de invitados.

Documentar acceso compartido, visibilidad de puertos y precauciones de seguridad. Usar variables de entorno, no URLs fijas ni secretos en el repositorio.

## 18. PRUEBAS Y CRITERIOS DE ACEPTACIÓN

Probar:

- Creación de sesión y código único de seis dígitos.
- Administrador registrado como participante.
- Ingreso válido, código inexistente, código cerrado y nombres duplicados.
- Múltiples participantes sincronizados.
- Voto válido, modificación durante Voting y rechazo tras Revealed.
- Privacidad de valores antes de Show hand.
- Show hand, resultado entero ajustado a la carta permitida más cercana, exclusión de abstenciones, desempate hacia el valor mayor y cero votos.
- New hand desde Voting y Revealed.
- End session y bloqueo posterior.
- Rechazo de acciones administrativas sin credenciales.
- Concurrencia y reconexión sin suplantación.
- Expiración y limpieza.
- Compilación y funcionamiento en Codespaces.

Incluir pruebas unitarias y de integración donde sea práctico.

## 19. DOCUMENTACIÓN

El `README.md` debe incluir objetivo, stack, arquitectura, requisitos, instalación, comandos de ejecución, configuración de Codespaces, puertos, SignalR, cómo crear y unirse a sesiones, pruebas, limitaciones de memoria y solución de problemas.

## 20. PLAN DE IMPLEMENTACIÓN

- Fase 1: estructura, React/TypeScript/Vite, ASP.NET Core, Tailwind, Codespaces y comunicación básica.
- Fase 2: SessionManager, IDs, creación e ingreso, validaciones.
- Fase 3: SignalR, grupos, eventos, sincronización y reconexión.
- Fase 4: cartas, votos privados, Show hand, promedio y New hand.
- Fase 5: controles administrativos, permisos, End session, expiración y errores.
- Fase 6: interfaz responsiva, estados, accesibilidad y pulido visual.
- Fase 7: pruebas, escenarios multiusuario, documentación y verificación final.

## 21. INSTRUCCIÓN INICIAL PARA GITHUB COPILOT AGENT

Primero lee todos los requerimientos, identifica inconsistencias y propone arquitectura, modelos, contratos, eventos y plan por fases.

Después implementa únicamente la Fase 1 con código real, no pseudocódigo.

Verifica compilación y pruebas disponibles. Resume archivos creados, comandos ejecutados y limitaciones.

No avances a la Fase 2 sin confirmación.

En fases posteriores, no modifiques funcionalidad no relacionada. Prioriza un MVP ligero, seguro, funcional y mantenible.
