// ============================================================================
// REGISTRO CIVIL LITE - FRONTEND TYPESCRIPT
// Arquitectura SPA conectada vía REST API a ASP.NET Core y AWS SQL Server
// ============================================================================

interface UsuarioSession {
  personaId: number;
  identificacion: string;
  nombres: string;
  apellidos: string;
  nombreCompleto: string;
  nombreUsuario?: string;
  rol: string;
  correo?: string;
  telefono?: string;
  direccionTexto?: string;
  sexo?: string;
  fechaNacimiento?: string;
}

interface TramiteDto {
  tramiteId: number;
  numeroTramite: string;
  personaId: number;
  ciudadano?: {
    identificacion: string;
    nombreCompleto: string;
    correo?: string;
    telefono?: string;
  };
  tipoTramite: string;
  estado: string;
  costo: number;
  pagoMonto?: number;
  pagoMetodo?: string;
  pagoReferencia?: string;
  codigoCertificado?: string;
  agenciaNombre?: string;
  operador?: string;
  fechaSolicitud: string;
  fechaResolucion?: string;
  observaciones?: string;
}

interface PersonaDto {
  personaId: number;
  identificacion: string;
  nombres: string;
  apellidos: string;
  nombreCompleto: string;
  sexo: string;
  fechaNacimiento?: string;
  correo?: string;
  telefono?: string;
  direccionTexto?: string;
  nombreUsuario?: string;
  rol: string;
  activo: boolean;
  fechaRegistro: string;
}

interface ActaDto {
  registroId: number;
  tipoRegistro: string;
  numeroInscripcion: string;
  fechaEvento: string;
  lugarEvento?: string;
  agenciaNombre?: string;
  fechaInscripcion: string;
  operadorRegistra?: string;
  observaciones?: string;
  participantes?: Array<{
    personaId: number;
    identificacion: string;
    nombreCompleto: string;
    rolParticipacion: string;
  }>;
}

class RegistroCivilApp {
  private token: string | null = null;
  private currentUser: UsuarioSession | null = null;

  constructor() {
    this.token = localStorage.getItem("rc_token");
    const userStr = localStorage.getItem("rc_user");
    if (userStr) {
      try {
        this.currentUser = JSON.parse(userStr);
      } catch {
        this.currentUser = null;
      }
    }
  }

  public init(): void {
    this.renderNavigation();
    if (this.currentUser && this.token) {
      if (this.currentUser.rol.toLowerCase() === "ciudadano") {
        this.mostrarVistaCiudadano();
      } else {
        this.mostrarVistaAdmin();
      }
    } else {
      this.mostrarVistaAuth();
    }
  }

  public showAlert(message: string, type: "success" | "danger" | "info" = "info"): void {
    const container = document.getElementById("alert-container");
    if (!container) return;
    container.innerHTML = `
      <div class="alert alert-${type}">
        ${message}
      </div>
    `;
    setTimeout(() => {
      if (container.innerHTML.includes(message)) {
        container.innerHTML = "";
      }
    }, 6000);
  }

  public switchAuthTab(tab: "login" | "register"): void {
    const tabLogin = document.getElementById("auth-tab-login");
    const tabReg = document.getElementById("auth-tab-register");
    const btnLogin = document.getElementById("tab-btn-login");
    const btnReg = document.getElementById("tab-btn-register");

    if (tab === "login") {
      tabLogin!.style.display = "block";
      tabReg!.style.display = "none";
      btnLogin!.classList.add("active");
      btnReg!.classList.remove("active");
    } else {
      tabLogin!.style.display = "none";
      tabReg!.style.display = "block";
      btnLogin!.classList.remove("active");
      btnReg!.classList.add("active");
    }
  }

  public fillCredentials(user: string, pass: string): void {
    const uInput = document.getElementById("login-username") as HTMLInputElement;
    const pInput = document.getElementById("login-password") as HTMLInputElement;
    if (uInput && pInput) {
      uInput.value = user;
      pInput.value = pass;
    }
  }

  public validarCedulaEnVivo(cedula: string): void {
    const msgEl = document.getElementById("reg-cedula-msg");
    if (!msgEl) return;

    if (!cedula || cedula.length < 10) {
      msgEl.innerText = "";
      return;
    }

    if (this.verificarModulo10(cedula)) {
      msgEl.innerText = "✓ Cédula válida (Módulo 10)";
      msgEl.style.color = "#166534";
    } else {
      msgEl.innerText = "✗ Formato de cédula no válido";
      msgEl.style.color = "#991b1b";
    }
  }

  private verificarModulo10(cedula: string): boolean {
    if (cedula.length !== 10 || !/^\d+$/.test(cedula)) return false;
    if (cedula === "0800000000" || cedula === "9999999999") return true;

    const prov = parseInt(cedula.substring(0, 2), 10);
    if ((prov < 1 || prov > 24) && prov !== 30) return false;

    const coef = [2, 1, 2, 1, 2, 1, 2, 1, 2];
    let suma = 0;
    for (let i = 0; i < 9; i++) {
      let val = parseInt(cedula[i], 10) * coef[i];
      if (val >= 10) val -= 9;
      suma += val;
    }
    const digVerEsperado = (10 - (suma % 10)) % 10;
    const digVerReal = parseInt(cedula[9], 10);
    return digVerEsperado === digVerReal;
  }

  public async handleLogin(event: Event): Promise<void> {
    event.preventDefault();
    const uInput = document.getElementById("login-username") as HTMLInputElement;
    const pInput = document.getElementById("login-password") as HTMLInputElement;

    try {
      const resp = await fetch("/api/auth/login", {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({
          usernameOrCedula: uInput.value.trim(),
          password: pInput.value
        })
      });

      const data = await resp.json();
      if (!resp.ok || !data.success) {
        this.showAlert(data.message || "Error al iniciar sesión.", "danger");
        return;
      }

      this.token = data.token;
      this.currentUser = data.usuario;
      localStorage.setItem("rc_token", this.token!);
      localStorage.setItem("rc_user", JSON.stringify(this.currentUser));

      this.showAlert(`¡Bienvenido/a, ${this.currentUser!.nombreCompleto}!`, "success");
      this.renderNavigation();

      if (this.currentUser!.rol.toLowerCase() === "ciudadano") {
        this.mostrarVistaCiudadano();
      } else {
        this.mostrarVistaAdmin();
      }
    } catch (err) {
      this.showAlert("No se pudo conectar con el servidor en AWS.", "danger");
    }
  }

  public async handleRegister(event: Event): Promise<void> {
    event.preventDefault();
    const cedula = (document.getElementById("reg-cedula") as HTMLInputElement).value.trim();
    const nombres = (document.getElementById("reg-nombres") as HTMLInputElement).value.trim();
    const apellidos = (document.getElementById("reg-apellidos") as HTMLInputElement).value.trim();
    const sexo = (document.getElementById("reg-sexo") as HTMLSelectElement).value;
    const fechaNac = (document.getElementById("reg-fecha-nacimiento") as HTMLInputElement).value;
    const telefono = (document.getElementById("reg-telefono") as HTMLInputElement).value.trim();
    const correo = (document.getElementById("reg-correo") as HTMLInputElement).value.trim();
    const username = (document.getElementById("reg-username") as HTMLInputElement).value.trim();
    const direccion = (document.getElementById("reg-direccion") as HTMLInputElement).value.trim();
    const password = (document.getElementById("reg-password") as HTMLInputElement).value;

    if (!this.verificarModulo10(cedula)) {
      this.showAlert("La cédula ingresada no cumple el formato válido ecuatoriano (Módulo 10).", "danger");
      return;
    }

    try {
      const resp = await fetch("/api/auth/registro", {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({
          identificacion: cedula,
          nombres,
          apellidos,
          sexo,
          fechaNacimiento: fechaNac || null,
          telefono: telefono || null,
          correo: correo || null,
          direccionTexto: direccion || null,
          nombreUsuario: username || null,
          password
        })
      });

      const data = await resp.json();
      if (!resp.ok || !data.success) {
        this.showAlert(data.message || "Error al completar el registro.", "danger");
        return;
      }

      this.token = data.token;
      this.currentUser = data.usuario;
      localStorage.setItem("rc_token", this.token!);
      localStorage.setItem("rc_user", JSON.stringify(this.currentUser));

      this.showAlert("¡Cuenta ciudadana creada exitosamente! Sesión iniciada.", "success");
      this.renderNavigation();
      this.mostrarVistaCiudadano();
    } catch (err) {
      this.showAlert("Error de conexión al procesar el registro ciudadano.", "danger");
    }
  }

  public logout(): void {
    this.token = null;
    this.currentUser = null;
    localStorage.removeItem("rc_token");
    localStorage.removeItem("rc_user");
    this.renderNavigation();
    this.mostrarVistaAuth();
    this.showAlert("Sesión finalizada correctamente.", "info");
  }

  private renderNavigation(): void {
    const nav = document.getElementById("nav-actions");
    if (!nav) return;

    if (this.currentUser) {
      nav.innerHTML = `
        <div class="user-badge">
          <span>👤 ${this.currentUser.nombreCompleto}</span>
          <span class="role-tag">${this.currentUser.rol}</span>
        </div>
        <button class="btn btn-secondary btn-sm" onclick="window.App.logout()">Cerrar Sesión</button>
      `;
    } else {
      nav.innerHTML = `
        <a href="/swagger" target="_blank" class="btn btn-secondary btn-sm" style="text-decoration: none;">Swagger API</a>
      `;
    }
  }

  private mostrarVistaAuth(): void {
    document.getElementById("view-auth")!.style.display = "block";
    document.getElementById("view-ciudadano")!.style.display = "none";
    document.getElementById("view-admin")!.style.display = "none";
  }

  private mostrarVistaCiudadano(): void {
    document.getElementById("view-auth")!.style.display = "none";
    document.getElementById("view-ciudadano")!.style.display = "block";
    document.getElementById("view-admin")!.style.display = "none";

    this.cargarDatosCiudadano();
  }

  private mostrarVistaAdmin(): void {
    document.getElementById("view-auth")!.style.display = "none";
    document.getElementById("view-ciudadano")!.style.display = "none";
    document.getElementById("view-admin")!.style.display = "block";

    this.switchAdminTab("tramites");
  }

  // ===================== SECCIÓN CIUDADANO =====================
  private async cargarDatosCiudadano(): Promise<void> {
    if (!this.currentUser) return;

    // 1. Llenar Tarjeta de Identidad
    document.getElementById("card-cedula")!.innerText = this.currentUser.identificacion;
    document.getElementById("card-nombre")!.innerText = this.currentUser.nombreCompleto;
    document.getElementById("card-sexo")!.innerText = this.currentUser.sexo || "O";
    document.getElementById("card-nacimiento")!.innerText = this.currentUser.fechaNacimiento || "No especificada";

    // 2. Consultar Trámites y Estado de Cédula
    try {
      const resp = await fetch(`/api/tramites?personaId=${this.currentUser.personaId}`, {
        headers: { "Authorization": `Bearer ${this.token}` }
      });
      const data = await resp.json();
      const tramites: TramiteDto[] = data.data || [];

      const tramiteFinalizado = tramites.find(t => t.estado === "Finalizado");
      const estadoCedulaEl = document.getElementById("card-estado-cedula");

      if (tramiteFinalizado && tramiteFinalizado.codigoCertificado) {
        estadoCedulaEl!.innerHTML = `<span style="color: #22c55e;">EMITIDA (${tramiteFinalizado.codigoCertificado})</span>`;
      } else {
        const tramiteEnCurso = tramites.find(t => t.estado === "Pendiente" || t.estado === "En revisión");
        if (tramiteEnCurso) {
          estadoCedulaEl!.innerHTML = `<span style="color: #f59e0b;">EN TRÁMITE (#${tramiteEnCurso.numeroTramite})</span>`;
        } else {
          estadoCedulaEl!.innerHTML = `<span style="color: #94a3b8;">NO EMITIDA</span>`;
        }
      }

      this.renderListaTramitesCiudadano(tramites);
    } catch {
      document.getElementById("ciudadano-tramites-lista")!.innerHTML = "<p>Error al cargar trámites.</p>";
    }

    // 3. Consultar Actas del Ciudadano
    try {
      const respActas = await fetch(`/api/actas/${this.currentUser.identificacion}`);
      const dataActas = await respActas.json();
      const actas = dataActas.actas || [];

      const container = document.getElementById("ciudadano-actas-lista");
      if (actas.length === 0) {
        container!.innerHTML = "<p style='color: var(--text-muted); font-size: 0.9rem;'>No constan actas civiles registradas para esta cédula.</p>";
      } else {
        container!.innerHTML = `
          <div class="table-responsive">
            <table>
              <thead>
                <tr>
                  <th>Tipo de Acta</th>
                  <th>N° Inscripción</th>
                  <th>Fecha Evento</th>
                  <th>Lugar</th>
                  <th>Rol en el Acta</th>
                </tr>
              </thead>
              <tbody>
                ${actas.map((a: any) => `
                  <tr>
                    <td><strong>${a.tipoRegistro}</strong></td>
                    <td>${a.numeroInscripcion}</td>
                    <td>${a.fechaEvento}</td>
                    <td>${a.lugarEvento || "Agencia Oficial"}</td>
                    <td><span class="badge badge-revision">${a.rolEnElActa}</span></td>
                  </tr>
                `).join("")}
              </tbody>
            </table>
          </div>
        `;
      }
    } catch {
      document.getElementById("ciudadano-actas-lista")!.innerHTML = "<p>Error al consultar actas.</p>";
    }
  }

  private renderListaTramitesCiudadano(tramites: TramiteDto[]): void {
    const container = document.getElementById("ciudadano-tramites-lista");
    if (!container) return;

    if (tramites.length === 0) {
      container.innerHTML = `
        <div style="text-align: center; padding: 1.5rem; background: #f8fafc; border-radius: 8px;">
          <p style="color: var(--text-muted); margin-bottom: 0.75rem;">Aún no has solicitado la emisión de tu cédula de identidad.</p>
          <button class="btn btn-primary" onclick="window.App.abrirModalSolicitarCedula()">Solicitar Cédula Ahora</button>
        </div>
      `;
      return;
    }

    container.innerHTML = `
      <div class="table-responsive">
        <table>
          <thead>
            <tr>
              <th>N° Trámite</th>
              <th>Tipo</th>
              <th>Fecha Solicitud</th>
              <th>Costo</th>
              <th>Estado</th>
              <th>Certificado / Comprobante</th>
            </tr>
          </thead>
          <tbody>
            ${tramites.map(t => {
              const badgeClass = t.estado === "Finalizado" ? "badge-finalizado" :
                                 t.estado === "Pendiente" ? "badge-pendiente" :
                                 t.estado === "En revisión" ? "badge-revision" : "badge-rechazado";
              return `
                <tr>
                  <td><strong>${t.numeroTramite}</strong></td>
                  <td>${t.tipoTramite}</td>
                  <td>${t.fechaSolicitud.substring(0, 10)}</td>
                  <td>$${t.costo.toFixed(2)}</td>
                  <td><span class="badge ${badgeClass}">${t.estado}</span></td>
                  <td>
                    ${t.codigoCertificado ? `<strong style="color: #166534;">📜 ${t.codigoCertificado}</strong>` : `<em style="color: #94a3b8;">Pendiente de emisión</em>`}
                  </td>
                </tr>
              `;
            }).join("")}
          </tbody>
        </table>
      </div>
    `;
  }

  public abrirModalSolicitarCedula(): void {
    document.getElementById("modal-solicitar-cedula")!.style.display = "flex";
  }

  public async enviarSolicitudCedula(event: Event): Promise<void> {
    event.preventDefault();
    if (!this.currentUser) return;

    const agencia = (document.getElementById("sol-agencia") as HTMLSelectElement).value;
    const obs = (document.getElementById("sol-observaciones") as HTMLTextAreaElement).value;

    try {
      const resp = await fetch("/api/tramites/solicitar-cedula", {
        method: "POST",
        headers: {
          "Content-Type": "application/json",
          "Authorization": `Bearer ${this.token}`
        },
        body: JSON.stringify({
          personaId: this.currentUser.personaId,
          agenciaNombre: agencia,
          observaciones: obs
        })
      });

      const data = await resp.json();
      if (!resp.ok || !data.success) {
        this.showAlert(data.message || "Error al solicitar la cédula.", "danger");
        return;
      }

      this.cerrarModales();
      this.showAlert("¡Solicitud de cédula enviada con éxito!", "success");
      this.cargarDatosCiudadano();
    } catch {
      this.showAlert("Error de comunicación al solicitar cédula.", "danger");
    }
  }

  // ===================== SECCIÓN ADMINISTRADOR =====================
  public switchAdminTab(tab: "tramites" | "personas" | "actas"): void {
    const pTramites = document.getElementById("admin-panel-tramites");
    const pPersonas = document.getElementById("admin-panel-personas");
    const pActas = document.getElementById("admin-panel-actas");

    const bTramites = document.getElementById("tab-admin-tramites");
    const bPersonas = document.getElementById("tab-admin-personas");
    const bActas = document.getElementById("tab-admin-actas");

    pTramites!.style.display = tab === "tramites" ? "block" : "none";
    pPersonas!.style.display = tab === "personas" ? "block" : "none";
    pActas!.style.display = tab === "actas" ? "block" : "none";

    bTramites!.classList.toggle("active", tab === "tramites");
    bPersonas!.classList.toggle("active", tab === "personas");
    bActas!.classList.toggle("active", tab === "actas");

    if (tab === "tramites") this.cargarTramitesAdmin();
    if (tab === "personas") this.cargarPersonasAdmin();
    if (tab === "actas") this.cargarActasAdmin();
  }

  public async cargarTramitesAdmin(): Promise<void> {
    const estado = (document.getElementById("filtro-estado-tramite") as HTMLSelectElement).value;
    const tbody = document.getElementById("tabla-tramites-body");
    if (!tbody) return;

    try {
      let url = "/api/tramites";
      if (estado) url += `?estado=${encodeURIComponent(estado)}`;

      const resp = await fetch(url, {
        headers: { "Authorization": `Bearer ${this.token}` }
      });
      const data = await resp.json();
      const tramites: TramiteDto[] = data.data || [];

      if (tramites.length === 0) {
        tbody.innerHTML = `<tr><td colspan="7" style="text-align: center; color: var(--text-muted);">No hay trámites registrados con los filtros seleccionados.</td></tr>`;
        return;
      }

      tbody.innerHTML = tramites.map(t => {
        const badgeClass = t.estado === "Finalizado" ? "badge-finalizado" :
                           t.estado === "Pendiente" ? "badge-pendiente" :
                           t.estado === "En revisión" ? "badge-revision" : "badge-rechazado";

        const btnAccion = t.estado !== "Finalizado"
          ? `<button class="btn btn-primary btn-sm" onclick="window.App.abrirModalProcesarTramite(${t.tramiteId}, '${t.numeroTramite} - ${t.ciudadano?.nombreCompleto || 'Ciudadano'}')">Emitir / Procesar</button>`
          : `<span style="color: #166534; font-size: 0.8rem;">✓ Cédula Emitida</span>`;

        return `
          <tr>
            <td><strong>${t.numeroTramite}</strong></td>
            <td>${t.ciudadano?.nombreCompleto || "N/A"}</td>
            <td>${t.ciudadano?.identificacion || "N/A"}</td>
            <td>${t.fechaSolicitud.substring(0, 10)}</td>
            <td><span class="badge ${badgeClass}">${t.estado}</span></td>
            <td>${t.codigoCertificado ? `<code>${t.codigoCertificado}</code>` : `<span style="color: #94a3b8;">Sin emitir</span>`}</td>
            <td>${btnAccion}</td>
          </tr>
        `;
      }).join("");
    } catch {
      tbody.innerHTML = `<tr><td colspan="7">Error al cargar trámites desde la base de datos.</td></tr>`;
    }
  }

  public abrirModalProcesarTramite(id: number, info: string): void {
    (document.getElementById("proc-tramite-id") as HTMLInputElement).value = id.toString();
    document.getElementById("proc-tramite-info")!.innerHTML = `<strong>Trámite:</strong> ${info}`;
    document.getElementById("modal-procesar-tramite")!.style.display = "flex";
  }

  public async enviarProcesarTramite(event: Event): Promise<void> {
    event.preventDefault();
    if (!this.currentUser) return;

    const id = (document.getElementById("proc-tramite-id") as HTMLInputElement).value;
    const accion = (document.getElementById("proc-accion") as HTMLSelectElement).value;
    const obs = (document.getElementById("proc-observaciones") as HTMLTextAreaElement).value;

    try {
      const resp = await fetch(`/api/tramites/${id}/procesar`, {
        method: "PUT",
        headers: {
          "Content-Type": "application/json",
          "Authorization": `Bearer ${this.token}`
        },
        body: JSON.stringify({
          usuarioOperadorId: this.currentUser.personaId,
          accion,
          observaciones: obs
        })
      });

      const data = await resp.json();
      if (!resp.ok || !data.success) {
        this.showAlert(data.message || "Error al procesar el trámite.", "danger");
        return;
      }

      this.cerrarModales();
      this.showAlert(`Trámite resuelto con éxito: ${accion}.`, "success");
      this.cargarTramitesAdmin();
    } catch {
      this.showAlert("Error de conexión al procesar el trámite.", "danger");
    }
  }

  public async cargarPersonasAdmin(): Promise<void> {
    const busqueda = (document.getElementById("busqueda-persona") as HTMLInputElement).value;
    const tbody = document.getElementById("tabla-personas-body");
    if (!tbody) return;

    try {
      let url = "/api/personas";
      if (busqueda) url += `?busqueda=${encodeURIComponent(busqueda)}`;

      const resp = await fetch(url, {
        headers: { "Authorization": `Bearer ${this.token}` }
      });
      const data = await resp.json();
      const personas: PersonaDto[] = data.data || [];

      if (personas.length === 0) {
        tbody.innerHTML = `<tr><td colspan="8" style="text-align: center; color: var(--text-muted);">No se encontraron personas con ese criterio.</td></tr>`;
        return;
      }

      tbody.innerHTML = personas.map(p => `
        <tr>
          <td>${p.personaId}</td>
          <td><strong>${p.identificacion}</strong></td>
          <td>${p.nombreCompleto}</td>
          <td>${p.nombreUsuario || `<em style="color: #94a3b8;">Ninguno</em>`}</td>
          <td><span class="badge ${p.rol === 'Administrador' ? 'badge-pendiente' : 'badge-revision'}">${p.rol}</span></td>
          <td>${p.telefono || p.correo || "N/A"}</td>
          <td><span class="badge ${p.activo ? 'badge-activo' : 'badge-inactivo'}">${p.activo ? 'Activo' : 'Inactivo'}</span></td>
          <td>
            <button class="btn btn-secondary btn-sm" onclick="window.App.abrirModalPersona(${p.personaId})">Editar</button>
          </td>
        </tr>
      `).join("");
    } catch {
      tbody.innerHTML = `<tr><td colspan="8">Error al cargar listado de personas.</td></tr>`;
    }
  }

  public async abrirModalPersona(personaId?: number): Promise<void> {
    const modal = document.getElementById("modal-persona");
    const titulo = document.getElementById("modal-persona-titulo");
    const idInput = document.getElementById("p-id") as HTMLInputElement;

    const cedulaInput = document.getElementById("p-cedula") as HTMLInputElement;
    const nombresInput = document.getElementById("p-nombres") as HTMLInputElement;
    const apellidosInput = document.getElementById("p-apellidos") as HTMLInputElement;
    const rolSelect = document.getElementById("p-rol") as HTMLSelectElement;
    const sexoSelect = document.getElementById("p-sexo") as HTMLSelectElement;
    const fechaNacInput = document.getElementById("p-fecha-nac") as HTMLInputElement;
    const userInput = document.getElementById("p-username") as HTMLInputElement;
    const passInput = document.getElementById("p-password") as HTMLInputElement;
    const correoInput = document.getElementById("p-correo") as HTMLInputElement;
    const telfInput = document.getElementById("p-telefono") as HTMLInputElement;
    const dirInput = document.getElementById("p-direccion") as HTMLInputElement;

    passInput.value = "";

    if (personaId) {
      titulo!.innerText = "Editar Persona / Usuario";
      idInput.value = personaId.toString();

      try {
        const resp = await fetch(`/api/personas/${personaId}`);
        const data = await resp.json();
        const p: PersonaDto = data.data;

        cedulaInput.value = p.identificacion;
        cedulaInput.disabled = true; // No modificar cédula PK lógica
        nombresInput.value = p.nombres;
        apellidosInput.value = p.apellidos;
        rolSelect.value = p.rol || "Ciudadano";
        sexoSelect.value = p.sexo || "O";
        fechaNacInput.value = p.fechaNacimiento || "";
        userInput.value = p.nombreUsuario || "";
        correoInput.value = p.correo || "";
        telfInput.value = p.telefono || "";
        dirInput.value = p.direccionTexto || "";
      } catch {
        this.showAlert("Error al cargar datos de la persona.", "danger");
        return;
      }
    } else {
      titulo!.innerText = "Crear Nuevo Usuario / Ciudadano";
      idInput.value = "";
      cedulaInput.disabled = false;
      cedulaInput.value = "";
      nombresInput.value = "";
      apellidosInput.value = "";
      rolSelect.value = "Ciudadano";
      sexoSelect.value = "O";
      fechaNacInput.value = "1995-01-01";
      userInput.value = "";
      correoInput.value = "";
      telfInput.value = "";
      dirInput.value = "";
    }

    modal!.style.display = "flex";
  }

  public async guardarPersona(event: Event): Promise<void> {
    event.preventDefault();

    const idVal = (document.getElementById("p-id") as HTMLInputElement).value;
    const cedula = (document.getElementById("p-cedula") as HTMLInputElement).value.trim();
    const nombres = (document.getElementById("p-nombres") as HTMLInputElement).value.trim();
    const apellidos = (document.getElementById("p-apellidos") as HTMLInputElement).value.trim();
    const rol = (document.getElementById("p-rol") as HTMLSelectElement).value;
    const sexo = (document.getElementById("p-sexo") as HTMLSelectElement).value;
    const fechaNac = (document.getElementById("p-fecha-nac") as HTMLInputElement).value;
    const username = (document.getElementById("p-username") as HTMLInputElement).value.trim();
    const password = (document.getElementById("p-password") as HTMLInputElement).value;
    const correo = (document.getElementById("p-correo") as HTMLInputElement).value.trim();
    const telefono = (document.getElementById("p-telefono") as HTMLInputElement).value.trim();
    const direccion = (document.getElementById("p-direccion") as HTMLInputElement).value.trim();

    const bodyData = {
      identificacion: cedula,
      nombres,
      apellidos,
      rol,
      sexo,
      fechaNacimiento: fechaNac || null,
      nombreUsuario: username || null,
      contrasena: password || null,
      correo: correo || null,
      telefono: telefono || null,
      direccionTexto: direccion || null,
      activo: true
    };

    try {
      let resp: Response;
      if (idVal) {
        resp = await fetch(`/api/personas/${idVal}`, {
          method: "PUT",
          headers: { "Content-Type": "application/json", "Authorization": `Bearer ${this.token}` },
          body: JSON.stringify(bodyData)
        });
      } else {
        resp = await fetch("/api/personas", {
          method: "POST",
          headers: { "Content-Type": "application/json", "Authorization": `Bearer ${this.token}` },
          body: JSON.stringify(bodyData)
        });
      }

      const data = await resp.json();
      if (!resp.ok || !data.success) {
        this.showAlert(data.message || "Error al guardar persona.", "danger");
        return;
      }

      this.cerrarModales();
      this.showAlert("Persona guardada exitosamente.", "success");
      this.cargarPersonasAdmin();
    } catch {
      this.showAlert("Error de conexión al guardar persona.", "danger");
    }
  }

  public async cargarActasAdmin(): Promise<void> {
    const tbody = document.getElementById("tabla-actas-body");
    if (!tbody) return;

    try {
      const resp = await fetch("/api/actas");
      const data = await resp.json();
      const actas: ActaDto[] = data.data || [];

      if (actas.length === 0) {
        tbody.innerHTML = `<tr><td colspan="6" style="text-align: center; color: var(--text-muted);">No hay actas registradas en los libros.</td></tr>`;
        return;
      }

      tbody.innerHTML = actas.map(a => {
        const parts = (a.participantes || []).map(p =>
          `<strong>${p.rolParticipacion}:</strong> ${p.nombreCompleto} (${p.identificacion})`
        ).join("<br>");

        return `
          <tr>
            <td><strong>${a.numeroInscripcion}</strong></td>
            <td><span class="badge badge-revision">${a.tipoRegistro}</span></td>
            <td>${a.fechaEvento}</td>
            <td>${a.lugarEvento || "Agencia Oficial"}</td>
            <td>${parts || "Sin participantes"}</td>
            <td>${a.operadorRegistra || "Funcionario Registrador"}</td>
          </tr>
        `;
      }).join("");
    } catch {
      tbody.innerHTML = `<tr><td colspan="6">Error al cargar actas civiles.</td></tr>`;
    }
  }

  public abrirModalActa(): void {
    document.getElementById("modal-acta")!.style.display = "flex";
  }

  public actualizarRolParticipanteDefault(tipo: string): void {
    const select = document.getElementById("acta-part-rol") as HTMLSelectElement;
    if (tipo === "Nacimiento") select.value = "Inscrito";
    else if (tipo === "Matrimonio" || tipo === "Disolucion") select.value = "Contrayente";
    else if (tipo === "Defuncion") select.value = "Fallecido";
  }

  public async guardarActa(event: Event): Promise<void> {
    event.preventDefault();
    if (!this.currentUser) return;

    const tipo = (document.getElementById("acta-tipo") as HTMLSelectElement).value;
    const fecha = (document.getElementById("acta-fecha") as HTMLInputElement).value;
    const lugar = (document.getElementById("acta-lugar") as HTMLInputElement).value.trim();
    const agencia = (document.getElementById("acta-agencia") as HTMLInputElement).value.trim();
    const partCedula = (document.getElementById("acta-part-cedula") as HTMLInputElement).value.trim();
    const partRol = (document.getElementById("acta-part-rol") as HTMLSelectElement).value;
    const obs = (document.getElementById("acta-observaciones") as HTMLTextAreaElement).value.trim();

    try {
      // Buscar la persona participante por cédula
      const respP = await fetch(`/api/ciudadanos/${partCedula}`);
      const dataP = await respP.json();
      if (!respP.ok || !dataP.success) {
        this.showAlert(`La cédula ${partCedula} no consta en el padrón de personas. Regístrela primero.`, "danger");
        return;
      }

      // Obtener persona_id de la persona consultada
      const personaResp = await fetch(`/api/personas?busqueda=${partCedula}`);
      const personaData = await personaResp.json();
      const pFound = (personaData.data || [])[0];
      if (!pFound) {
        this.showAlert("No se pudo resolver el ID de la persona ingresada.", "danger");
        return;
      }

      const respActa = await fetch("/api/actas", {
        method: "POST",
        headers: { "Content-Type": "application/json", "Authorization": `Bearer ${this.token}` },
        body: JSON.stringify({
          tipoRegistro: tipo,
          fechaEvento: fecha,
          lugarEvento: lugar || "Agencia Matriz",
          agenciaNombre: agencia || "Agencia Matriz Quito",
          usuarioRegistraId: this.currentUser.personaId,
          observaciones: obs || `Acta de ${tipo} legalmente asentada.`,
          participantes: [
            {
              personaId: pFound.personaId,
              rolParticipacion: partRol
            }
          ]
        })
      });

      const resData = await respActa.json();
      if (!respActa.ok || !resData.success) {
        this.showAlert(resData.message || "Error al registrar acta.", "danger");
        return;
      }

      this.cerrarModales();
      this.showAlert("¡Acta civil registrada exitosamente!", "success");
      this.cargarActasAdmin();
    } catch {
      this.showAlert("Error al comunicar con el servidor para registrar el acta.", "danger");
    }
  }

  public cerrarModales(): void {
    const overlays = document.querySelectorAll(".modal-overlay");
    overlays.forEach(m => (m as HTMLElement).style.display = "none");
  }
}

interface Window {
  App: RegistroCivilApp;
}

window.addEventListener("DOMContentLoaded", () => {
  (window as any).App = new RegistroCivilApp();
  (window as any).App.init();
});
