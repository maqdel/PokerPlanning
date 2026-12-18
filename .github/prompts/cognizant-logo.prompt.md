# Prompt: Agregar el logo de Cognizant a las paginas

## Objetivo

Agregar una imagen del logo de Cognizant al lado izquierdo del menu principal de cada pagina de Poker Planning.

El cambio debe ser visual y discreto:

- El logo debe aparecer en la esquina superior izquierda.
- El logo debe estar alineado con el menu o encabezado actual.
- Las medidas, el alto, el ancho y la distribucion del menu no deben cambiar.
- El cambio no debe modificar la funcionalidad de sesiones, votos, navegacion, backend ni APIs.

## Contexto del proyecto

- Frontend: React, TypeScript y Vite.
- Estilos: Tailwind CSS.
- React Router controla las rutas:
  - `/`
  - `/create`
  - `/join`
  - `/session/:sessionId`
- El frontend vive en `frontend/`.
- La aplicacion ya puede contener un encabezado de sesion o elementos de navegacion distintos por pagina.

Antes de editar, lee los archivos relevantes bajo `frontend/src/`, especialmente `frontend/src/App.tsx` y las paginas bajo `frontend/src/pages/`.

## Recurso grafico

Usa un logo oficial de Cognizant provisto por el usuario o ya disponible en el repositorio.

- Coloca la imagen local en `frontend/public/`.
- Prefiere un archivo SVG y usa un PNG solo si no existe una version SVG.
- No uses un enlace externo a un CDN para mostrar el logo.
- No copies ni regeneres el logo desde una representacion aproximada.
- Si no existe una imagen oficial del logo y el usuario no la adjunta en el repositorio o chat, detente y solicita el archivo antes de implementar.

## Requisitos de implementacion

1. Identifica si existe un componente, encabezado o menu compartido.
2. Si existe una estructura compartida, integra el logo ahi para que aparezca en todas las rutas.
3. Si no existe una estructura compartida, crea un componente pequeno y reutilizable para el encabezado sin duplicar markup en las paginas.
4. Coloca el logo antes del contenido existente del menu, alineado a la izquierda.
5. Reserva unicamente el espacio necesario para la imagen y no expandas deliberadamente el menu.
6. Conserva el mismo alto actual del menu.
7. Utiliza dimensiones proporcionales y consistentes, por ejemplo `height: 28px` con ancho automatico, salvo que el menu existente tenga otra escala apropiada.
8. Evita texto adicional, fondos nuevos, bordes nuevos o cambios de color alrededor del logo.
9. La imagen debe incluir `alt="Cognizant"` y no debe ser un elemento interactivo a menos que el menu ya contemple su navegacion.
10. No oculte accidentalmente el logo en pantallas pequenas. Verifica movil, tablet y escritorio.

## Requisitos responsive y de accesibilidad

- Mantener legibilidad y proporcion en resoluciones desde 320 px.
- Asegurar suficiente contraste con el fondo.
- No superponer el logo sobre titulos, formularios, controles ni el enlace de regreso.
- Usar `object-fit: contain` o una clase equivalente para evitar deformaciones.
- Aplicar `aria-hidden="true"` solo si el nombre Cognizant ya aparece como texto visible; en este caso usa el texto alternativo definido arriba.
- Respetar las preferencias de movimiento reducido si se agrega alguna animacion.

## Restricciones

- No cambiar medidas globales de `body`, `main`, tarjetas ni botones.
- No cambiar el routing.
- No modificar servicios, session storage, SignalR ni credenciales.
- No agregar dependencias.
- No usar URLs absolutas del proyecto.
- No agregar backend, PostgreSQL, Redis, base de datos o cualquier otra persistencia.
- No usar secretos ni exponer credenciales.
- Mantener separacion public/private/revealed si se toca codigo de sesiones.

## Verificacion

Implementa el cambio de forma minima y verifica al menos:

1. Logo visible en `/`.
2. Logo visible en `/create`.
3. Logo visible en `/join`.
4. Logo visible en `/session/:sessionId`.
5. Sin cambios en el alto o ancho visible del menu existente.
6. Sin desborde horizontal en 320 px.
7. Sin errores en `npm run build`.
8. Sin errores en `npm run lint`.

Ejecuta los comandos desde `frontend/`.
