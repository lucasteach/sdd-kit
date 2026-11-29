# Doctrina SDD-Kit v1.1

1. **Intención antes del código**: ningún código funcional sin especificación o caso de uso aprobado.
2. **Borrador → ratificación → entregas acotadas**: alcance cerrado, hito visible.
3. **Decisiones fechadas y con estado**: abierta / ratificada / diferida; una decisión
   diferida nombra su fase o sprint de resolución.
4. **Commits atómicos**, árbol limpio, mensaje `type(scope): resumen`, hash citado
   en los reportes.
5. **Una tarea acotada a la vez** por agente; nunca dos agentes sobre el mismo
   directorio de trabajo.
6. **Regla anti-olvido**: toda idea diferida se registra en el backlog en el
   mismo commit que la difiere.
7. **Memoria del repositorio**: AGENT_STATE en cada fase o cada 3 commits; nuevo chat =
   « Lee docs/AGENT_STATE.md y continúa ».
8. **Validación del responsable**: ninguna tarea visual se cierra sin captura
   registrada o validación explícita del responsable.
9. **Capa de honestidad**: datos → renderizado real; ausencia → estado vacío con
   acción; fallo → alerta legible; éxito → solo si N > 0.
10. **Frontera de herramientas**: las herramientas internas no se filtran al código
    entregado; solo viajan bibliotecas públicas.
11. **Separación de espacios de nombres**: `Dn` nombra una decisión de spec/épica,
    `#N` nombra una regla dura de la doctrina. Nunca al revés.
    - *Ejemplo*: « D3 ratificada » apunta a la spec; « regla #12 » apunta a esta
      doctrina.
    - *Anti-patrón*: escribir « regla 3 » para una decisión o « D12 » para una regla
      de doctrina — el lector ya no sabe qué volver a leer.
12. **Auditoría forense antes de afirmar**: una hipótesis no es fuente hasta que se
    verifica contra el disco (archivo, línea, salida de comando).
    - *Ejemplo*: « falta el campo » se escribe tras un `grep -n`, no de memoria.
    - *Anti-patrón*: afirmar que un archivo contiene X porque un reporte anterior lo dijo.
13. **La memoria del agente es caché, nunca fuente**: lo que no está en el repositorio
    no existe; cualquier resumen o contexto de chat se descarta en cuanto contradice el repo.
    - *Ejemplo*: un hash de commit se relee con `git log`, nunca de memoria.
    - *Anti-patrón*: « según la sesión anterior, el test pasa ».
14. **Memoria volátil**: `AGENT_STATE.md` permanece bajo 5 KB y conserva solo el
    estado actual; el detalle forense pasa a `HISTORY_ARCHIVE`.
    - *Ejemplo*: la tabla de commits de sesión se limita a las últimas entradas y el
      resto se archiva.
    - *Anti-patrón*: un AGENT_STATE que repite toda la historia hasta volverse ilegible.
