const atual = TP.sessao();

if (atual && TP.$("loginForm")) {
    TP.painel(atual.usuario);
}

TP.formulario("loginForm", async dados => {
    const resposta = await TP.api("/Auth/login", {
        method: "POST",
        auth: false,
        body: {
            email: dados.get("email").trim(),
            password: dados.get("password")
        }
    });

    const usuario = TP.salvarSessao(
        resposta,
        dados.has("lembrar")
    );

    TP.painel(usuario);
});

const perfil = TP.$("role");
const convite = TP.$("codigoConvite");

if (perfil && convite) {
    function ajustarConvite() {
        const mediador = perfil.value === "mediador";

        TP.$("areaConvite").hidden = !mediador;
        convite.required = mediador;

        if (!mediador) convite.value = "";
    }

    perfil.addEventListener("change", ajustarConvite);
    ajustarConvite();
}

TP.formulario("cadastroForm", async dados => {
    const cadastro = {
        nome: dados.get("nome").trim(),
        email: dados.get("email").trim(),
        password: dados.get("password"),
        role: dados.get("role"),
        telefone: dados.get("telefone")?.trim() || null,
        lgpd: dados.has("lgpd"),
        codigoConvite: dados.get("codigoConvite")?.trim() || null
    };

    await TP.api("/Auth/cadastro", {
        method: "POST",
        auth: false,
        body: cadastro
    });

    const resposta = await TP.api("/Auth/login", {
        method: "POST",
        auth: false,
        body: {
            email: cadastro.email,
            password: cadastro.password
        }
    });

    TP.painel(TP.salvarSessao(resposta, false));
});

document.querySelectorAll("[data-ver-senha]").forEach(botao => {
    const campo = botao.closest(".campo-senha")?.querySelector("input");

    if (!campo) return;

    const mostrarTexto = botao.getAttribute("aria-label") || "Mostrar senha";
    const ocultarTexto = mostrarTexto.replace("Mostrar", "Ocultar");

    botao.addEventListener("click", () => {
        const mostrar = campo.type === "password";
        campo.type = mostrar ? "text" : "password";
        botao.classList.toggle("ativo", mostrar);
        botao.setAttribute("aria-pressed", String(mostrar));
        botao.setAttribute("aria-label", mostrar ? ocultarTexto : mostrarTexto);
    });
});