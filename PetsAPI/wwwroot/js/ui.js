const TPUI = (() => {
    const FOCAVEIS = [
        "a[href]",
        "button:not([disabled])",
        "input:not([disabled])",
        "select:not([disabled])",
        "textarea:not([disabled])",
        "[tabindex]:not([tabindex='-1'])"
    ].join(",");

    let overlay = null;
    let dialogo = null;
    let tituloEl = null;
    let textoEl = null;
    let campoWrap = null;
    let campoLabel = null;
    let campo = null;
    let erroCampo = null;
    let btnCancelar = null;
    let btnConfirmar = null;
    let pilhaAvisos = null;
    let origemFoco = null;
    let resolverAtual = null;
    let modoAtual = "";
    let obrigatorio = false;
    let fila = Promise.resolve();

    function reduzido() {
        return window.matchMedia("(prefers-reduced-motion: reduce)").matches;
    }

    function garantirAvisos() {
        if (pilhaAvisos) return pilhaAvisos;

        pilhaAvisos = document.createElement("div");
        pilhaAvisos.className = "tp-avisos";
        pilhaAvisos.setAttribute("aria-live", "polite");
        pilhaAvisos.setAttribute("aria-relevant", "additions");
        document.body.append(pilhaAvisos);
        return pilhaAvisos;
    }

    function garantirDialogo() {
        if (overlay) return;

        overlay = document.createElement("div");
        overlay.className = "tp-overlay";
        overlay.hidden = true;

        dialogo = document.createElement("div");
        dialogo.className = "tp-dialogo";
        dialogo.setAttribute("aria-modal", "true");
        dialogo.tabIndex = -1;

        const cabeca = document.createElement("div");
        cabeca.className = "tp-dialogo-cabeca";

        tituloEl = document.createElement("h2");
        tituloEl.id = "tpDialogoTitulo";

        textoEl = document.createElement("p");
        textoEl.id = "tpDialogoTexto";
        textoEl.className = "tp-dialogo-texto";

        campoWrap = document.createElement("div");
        campoWrap.className = "tp-dialogo-campo";
        campoWrap.hidden = true;

        campoLabel = document.createElement("label");
        campoLabel.htmlFor = "tpDialogoCampo";

        campo = document.createElement("textarea");
        campo.id = "tpDialogoCampo";
        campo.rows = 5;
        campo.maxLength = 2000;

        erroCampo = document.createElement("p");
        erroCampo.className = "tp-dialogo-erro";
        erroCampo.hidden = true;
        erroCampo.setAttribute("role", "alert");

        campoWrap.append(campoLabel, campo, erroCampo);

        const acoes = document.createElement("div");
        acoes.className = "tp-dialogo-acoes";

        btnCancelar = document.createElement("button");
        btnCancelar.type = "button";
        btnCancelar.className = "btn-cinza";
        btnCancelar.textContent = "Cancelar";

        btnConfirmar = document.createElement("button");
        btnConfirmar.type = "button";
        btnConfirmar.textContent = "Confirmar";

        acoes.append(btnCancelar, btnConfirmar);
        cabeca.append(tituloEl);
        dialogo.append(cabeca, textoEl, campoWrap, acoes);
        overlay.append(dialogo);
        document.body.append(overlay);

        btnCancelar.addEventListener("click", () => fechar(valorCancelado()));
        btnConfirmar.addEventListener("click", confirmarAtual);
        overlay.addEventListener("mousedown", evento => {
            if (evento.target === overlay) fechar(valorCancelado());
        });
        document.addEventListener("keydown", aoTeclado, true);
    }

    function valorCancelado() {
        return modoAtual === "entrada" ? null : false;
    }

    function valorConfirmado() {
        if (modoAtual !== "entrada") return true;
        return campo.value;
    }

    function focaveis() {
        return [...dialogo.querySelectorAll(FOCAVEIS)].filter(item =>
            !item.hidden && item.offsetParent !== null
        );
    }

    function aoTeclado(evento) {
        if (!overlay || overlay.hidden) return;

        if (evento.key === "Escape") {
            evento.preventDefault();
            fechar(valorCancelado());
            return;
        }

        if (evento.key === "Enter" && modoAtual !== "entrada") {
            const alvo = evento.target;
            if (alvo === btnCancelar) return;
            if (alvo && alvo.tagName === "BUTTON" && alvo !== btnConfirmar) return;
            evento.preventDefault();
            confirmarAtual();
            return;
        }

        if (evento.key !== "Tab") return;

        const lista = focaveis();
        if (!lista.length) {
            evento.preventDefault();
            dialogo.focus();
            return;
        }

        const primeiro = lista[0];
        const ultimo = lista[lista.length - 1];

        if (evento.shiftKey && document.activeElement === primeiro) {
            evento.preventDefault();
            ultimo.focus();
        } else if (!evento.shiftKey && document.activeElement === ultimo) {
            evento.preventDefault();
            primeiro.focus();
        }
    }

    function confirmarAtual() {
        if (modoAtual === "entrada" && obrigatorio && !campo.value.trim()) {
            erroCampo.hidden = false;
            erroCampo.textContent = "Preencha este campo para continuar.";
            campo.setAttribute("aria-invalid", "true");
            campo.focus();
            return;
        }

        fechar(valorConfirmado());
    }

    function fechar(valor) {
        if (!overlay || overlay.hidden || !resolverAtual) return;

        const resolver = resolverAtual;
        resolverAtual = null;
        overlay.hidden = true;
        overlay.classList.remove("aberto", "irreversivel", "entrada");
        document.body.classList.remove("tp-dialogo-aberto");
        campo.removeAttribute("aria-invalid");
        erroCampo.hidden = true;
        erroCampo.textContent = "";

        const voltar = origemFoco;
        origemFoco = null;
        modoAtual = "";

        if (voltar && typeof voltar.focus === "function") {
            voltar.focus();
        }

        resolver(valor);
    }

    function abrir(opcoes) {
        garantirDialogo();

        return new Promise(resolve => {
            if (resolverAtual) fechar(valorCancelado());

            resolverAtual = resolve;
            origemFoco = document.activeElement;
            modoAtual = opcoes.modo;
            obrigatorio = !!opcoes.obrigatorio;

            dialogo.setAttribute(
                "role",
                opcoes.modo === "irreversivel" ? "alertdialog" : "dialog"
            );
            dialogo.setAttribute("aria-labelledby", "tpDialogoTitulo");
            dialogo.setAttribute("aria-describedby", "tpDialogoTexto");

            tituloEl.textContent = opcoes.titulo;
            textoEl.textContent = opcoes.mensagem || "";
            textoEl.hidden = !opcoes.mensagem;

            const entrada = opcoes.modo === "entrada";
            campoWrap.hidden = !entrada;
            overlay.classList.toggle("entrada", entrada);
            overlay.classList.toggle("irreversivel", opcoes.modo === "irreversivel");

            if (entrada) {
                campoLabel.textContent = opcoes.rotulo || "Informação";
                campo.placeholder = opcoes.placeholder || "";
                campo.value = opcoes.valor || "";
                campo.maxLength = opcoes.maxLength || 2000;
                campo.required = obrigatorio;
            }

            btnCancelar.textContent = opcoes.cancelar || "Cancelar";
            btnConfirmar.textContent = opcoes.confirmar ||
                (opcoes.modo === "irreversivel" ? "Confirmar exclusão" : "Confirmar");
            btnConfirmar.className = opcoes.modo === "irreversivel"
                ? "btn-vermelho"
                : (opcoes.classeConfirmar || "");

            overlay.hidden = false;
            document.body.classList.add("tp-dialogo-aberto");

            requestAnimationFrame(() => {
                overlay.classList.add("aberto");
                if (entrada) campo.focus();
                else btnConfirmar.focus();
            });
        });
    }

    function enfileirar(tarefa) {
        const executar = fila.then(tarefa, tarefa);
        fila = executar.then(() => undefined, () => undefined);
        return executar;
    }

    function pedirTexto(opcoes = {}) {
        return enfileirar(() => abrir({
            modo: "entrada",
            titulo: opcoes.titulo || "Informe os dados",
            mensagem: opcoes.mensagem || "",
            rotulo: opcoes.rotulo || "Informação",
            placeholder: opcoes.placeholder || "",
            valor: opcoes.valor || "",
            maxLength: opcoes.maxLength || 2000,
            obrigatorio: !!opcoes.obrigatorio,
            confirmar: opcoes.confirmar || "Enviar",
            cancelar: opcoes.cancelar || "Cancelar",
            classeConfirmar: opcoes.classeConfirmar || "btn-laranja"
        }));
    }

    function confirmar(opcoes = {}) {
        return enfileirar(() => abrir({
            modo: "confirmar",
            titulo: opcoes.titulo || "Confirmar ação",
            mensagem: opcoes.mensagem || "Deseja continuar?",
            confirmar: opcoes.confirmar || "Confirmar",
            cancelar: opcoes.cancelar || "Cancelar",
            classeConfirmar: opcoes.classeConfirmar || ""
        }));
    }

    function confirmarIrreversivel(opcoes = {}) {
        return enfileirar(() => abrir({
            modo: "irreversivel",
            titulo: opcoes.titulo || "Ação irreversível",
            mensagem: opcoes.mensagem ||
                "Esta ação não poderá ser desfeita. Deseja continuar?",
            confirmar: opcoes.confirmar || "Confirmar",
            cancelar: opcoes.cancelar || "Cancelar"
        }));
    }

    function mostrarAviso(texto, tipo) {
        const mensagem = String(texto || "").trim();
        if (!mensagem) return;

        const area = garantirAvisos();
        const aviso = document.createElement("div");
        aviso.className = "tp-aviso tp-aviso-" + tipo;
        aviso.setAttribute("role", tipo === "erro" ? "alert" : "status");

        const corpo = document.createElement("p");
        corpo.textContent = mensagem;

        const fecharAviso = document.createElement("button");
        fecharAviso.type = "button";
        fecharAviso.className = "tp-aviso-fechar";
        fecharAviso.setAttribute("aria-label", "Fechar aviso");
        fecharAviso.textContent = "×";

        aviso.append(corpo, fecharAviso);
        area.append(aviso);

        const remover = () => {
            aviso.classList.add("saindo");
            window.setTimeout(() => aviso.remove(), reduzido() ? 0 : 180);
        };

        fecharAviso.addEventListener("click", remover);
        window.setTimeout(remover, tipo === "erro" ? 7000 : 4200);
    }

    function toast(texto) {
        mostrarAviso(texto, "sucesso");
    }

    function erro(texto) {
        mostrarAviso(texto, "erro");
    }

    function info(texto) {
        mostrarAviso(texto, "info");
    }

    function limparAvisos() {
        if (pilhaAvisos) pilhaAvisos.replaceChildren();
    }

    return {
        pedirTexto,
        confirmar,
        confirmarIrreversivel,
        toast,
        erro,
        info,
        limparAvisos
    };
})();
