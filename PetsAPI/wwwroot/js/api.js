const TP = (() => {
    const CHAVE = "thunderpets_plano_b_sessao";

    const paineis = {
        adotante: "/painel-adotante.html",
        doador: "/painel-doador.html",
        mediador: "/painel-mediador.html"
    };

    const $ = id => document.getElementById(id);

    function limparSessao() {
        localStorage.removeItem(CHAVE);
        sessionStorage.removeItem(CHAVE);
    }

    function sair() {
        limparSessao();
        location.replace("/");
    }

    function normalizarUsuario(usuario) {
        return {
            ...usuario,
            id: Number(usuario.id ?? usuario.Id),
            nome: usuario.nome ?? usuario.Nome ?? "",
            email: usuario.email ?? usuario.Email ?? "",
            role: String(
                usuario.role ?? usuario.perfil ?? usuario.Perfil ?? ""
            ).toLowerCase(),
            ativo: usuario.ativo ?? usuario.Ativo
        };
    }

    function sessao() {
        for (const storage of [sessionStorage, localStorage]) {
            try {
                const dados = JSON.parse(storage.getItem(CHAVE));

                if (
                    dados?.token &&
                    dados.expiraEm > Date.now() &&
                    paineis[dados.usuario?.role]
                ) {
                    return dados;
                }

                storage.removeItem(CHAVE);
            } catch {
                storage.removeItem(CHAVE);
            }
        }

        return null;
    }

    function salvarSessao(resposta, lembrar) {
        if (!resposta?.token || !resposta?.usuario) {
            throw new Error("A API nao retornou uma sessao valida.");
        }

        const usuario = normalizarUsuario(resposta.usuario);

        if (!paineis[usuario.role]) {
            throw new Error("Perfil nao reconhecido.");
        }

        let expiraEm;

        try {
            const payload = resposta.token.split(".")[1]
                .replace(/-/g, "+").replace(/_/g, "/");

            expiraEm = Number(JSON.parse(atob(payload)).exp) * 1000;
        } catch {
            expiraEm = Date.parse(resposta.expiracao);
        }

        if (!Number.isFinite(expiraEm) || expiraEm <= Date.now()) {
            throw new Error("Token invalido ou expirado.");
        }

        limparSessao();

        const storage = lembrar ? localStorage : sessionStorage;

        storage.setItem(CHAVE, JSON.stringify({
            token: resposta.token,
            usuario,
            expiraEm
        }));

        return usuario;
    }

    function painel(usuario) {
        location.replace(paineis[usuario.role] || "/");
    }

    function proteger(role) {
        const atual = sessao();

        if (!atual) {
            sair();
            return null;
        }

        if (atual.usuario.role !== role) {
            painel(atual.usuario);
            return null;
        }

        document.querySelectorAll("[data-usuario]").forEach(item => {
            item.textContent = atual.usuario.nome;
        });

        document.querySelectorAll("[data-sair]").forEach(item => {
            item.addEventListener("click", sair);
        });

        return atual.usuario;
    }

    async function api(rota, opcoes = {}) {
        const {
            method = "GET",
            body,
            auth = true
        } = opcoes;

        const headers = {};
        const atual = sessao();

        if (auth) {
            if (!atual) {
                sair();
                throw new Error("Faca login novamente.");
            }

            headers.Authorization = "Bearer " + atual.token;
        }

        let conteudo;

        if (body instanceof FormData) {
            conteudo = body;
        } else if (body !== undefined) {
            headers["Content-Type"] = "application/json";
            conteudo = JSON.stringify(body);
        }

        const resposta = await fetch("/api" + rota, {
            method,
            headers,
            body: conteudo,
            cache: "no-store"
        });

        const texto = await resposta.text();
        let dados = null;

        if (texto) {
            try {
                dados = JSON.parse(texto);
            } catch {
                dados = texto;
            }
        }

        if (
            resposta.status === 401 &&
            auth &&
            sessao()?.token === atual?.token
        ) {
            sair();
        }

        if (!resposta.ok || dados?.success === false) {
            const validacao = dados?.errors
                ? Object.values(dados.errors).flat().join(" ")
                : "";

            throw new Error(
                dados?.mensagem ||
                dados?.error ||
                validacao ||
                dados?.title ||
                "Erro HTTP " + resposta.status
            );
        }

        return dados;
    }

    function mensagem(texto, erro = false) {
        const campo = $("mensagem");
        const conteudo = String(texto || "");

        if (campo) {
            campo.textContent = "";
            campo.classList.toggle("erro", false);
        }

        if (!conteudo) {
            if (typeof TPUI !== "undefined") TPUI.limparAvisos();
            return;
        }

        if (typeof TPUI !== "undefined") {
            if (erro) TPUI.erro(conteudo);
            else TPUI.toast(conteudo);
            return;
        }

        if (!campo) return;

        campo.textContent = conteudo;
        campo.classList.toggle("erro", erro);
    }

    function pedirTexto(opcoes) {
        if (typeof TPUI === "undefined") {
            throw new Error("A janela de preenchimento nao esta disponivel.");
        }

        return TPUI.pedirTexto(opcoes);
    }

    function confirmar(opcoes) {
        if (typeof TPUI === "undefined") {
            throw new Error("A janela de confirmacao nao esta disponivel.");
        }

        return TPUI.confirmar(opcoes);
    }

    function confirmarIrreversivel(opcoes) {
        if (typeof TPUI === "undefined") {
            throw new Error("A janela de confirmacao nao esta disponivel.");
        }

        return TPUI.confirmarIrreversivel(opcoes);
    }

    function elemento(tag, texto, classe) {
        const item = document.createElement(tag);

        if (texto !== undefined && texto !== null) {
            item.textContent = texto;
        }

        if (classe) item.className = classe;

        return item;
    }

    function botao(texto, acao, classe = "") {
        const item = elemento("button", texto, classe);
        item.type = "button";

        item.addEventListener("click", async () => {
            item.disabled = true;

            try {
                await acao();
            } catch (erro) {
                mensagem(erro.message, true);
            } finally {
                item.disabled = false;
            }
        });

        return item;
    }

    function formulario(id, acao) {
        const form = $(id);

        if (!form) return;

        form.addEventListener("submit", async event => {
            event.preventDefault();

            const submit = form.querySelector('[type="submit"]');

            if (submit) submit.disabled = true;

            mensagem("");

            try {
                await acao(new FormData(form), form);
            } catch (erro) {
                mensagem(erro.message, true);
            } finally {
                if (submit) submit.disabled = false;
            }
        });
    }

    function renderizar(id, lista, criarCard, textoVazio) {
        const area = $(id);

        if (!Array.isArray(lista)) {
            area.replaceChildren(elemento(
                "p",
                "Resposta inesperada da API.",
                "vazio vazio-erro"
            ));
            return;
        }

        if (!lista.length) {
            area.replaceChildren(elemento(
                "p",
                textoVazio || "Nenhum registro encontrado.",
                "vazio"
            ));
            return;
        }

        area.replaceChildren();
        lista.forEach(item => area.append(criarCard(item)));
    }

    async function carregar(id, rota, criarCard, auth = true, textoVazio) {
        $(id).replaceChildren(elemento("p", "Carregando...", "vazio"));

        try {
            const lista = await api(rota, { auth });
            renderizar(id, lista, criarCard, textoVazio);
            return lista;
        } catch (erro) {
            $(id).replaceChildren(elemento(
                "p",
                erro.message,
                "vazio vazio-erro"
            ));
            return null;
        }
    }

    function status(item) {
        return String(item.status || "").toLowerCase();
    }

    function chaveStatus(valor) {
        return String(valor).trim().toLowerCase()
            .replaceAll("á", "a").replaceAll("à", "a").replaceAll("ã", "a")
            .replaceAll("é", "e").replaceAll("ê", "e")
            .replaceAll("í", "i")
            .replaceAll("ó", "o").replaceAll("ô", "o").replaceAll("õ", "o")
            .replaceAll("ú", "u")
            .replaceAll("ç", "c");
    }

    function seloStatus(valor, tipoForcado) {
        const chave = chaveStatus(valor);
        const mapa = {
            aprovado: ["sucesso", "Aprovado"],
            aprovada: ["sucesso", "Aprovada"],
            disponivel: ["sucesso", "Disponível"],
            sucesso: ["sucesso", "Sucesso"],
            ativo: ["sucesso", "Ativo"],
            pendente: ["alerta", "Pendente"],
            "em analise": ["alerta", "Em análise"],
            rejeitado: ["perigo", "Rejeitado"],
            rejeitada: ["perigo", "Rejeitada"],
            indisponivel: ["perigo", "Indisponível"],
            erro: ["perigo", "Erro"],
            adotado: ["neutro", "Adotado"],
            encerrado: ["neutro", "Encerrado"],
            desativado: ["neutro", "Desativado"]
        };
        const encontrado = mapa[chave];
        const tipo = tipoForcado || encontrado?.[0] || "neutro";
        const rotulo = encontrado?.[1] || String(valor).trim();
        const icones = {
            sucesso: '<svg viewBox="0 0 24 24" aria-hidden="true"><path d="M5 12.5 9.2 17 19 7" fill="none" stroke="currentColor" stroke-width="2.6" stroke-linecap="round" stroke-linejoin="round"/></svg>',
            alerta: '<svg viewBox="0 0 24 24" aria-hidden="true"><circle cx="12" cy="12" r="8" fill="none" stroke="currentColor" stroke-width="2.2"/><path d="M12 8v5l3 2" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round"/></svg>',
            perigo: '<svg viewBox="0 0 24 24" aria-hidden="true"><path d="M7 7l10 10M17 7 7 17" fill="none" stroke="currentColor" stroke-width="2.6" stroke-linecap="round"/></svg>',
            neutro: '<svg viewBox="0 0 24 24" aria-hidden="true"><circle cx="12" cy="12" r="8" fill="none" stroke="currentColor" stroke-width="2.2"/><path d="M8 12h8" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round"/></svg>'
        };
        const selo = elemento("span", null, "selo selo-" + tipo);
        selo.insertAdjacentHTML("afterbegin", icones[tipo] || icones.neutro);
        selo.append(elemento("span", rotulo));
        return selo;
    }

    function linhaCard(texto) {
        const statusLinha = String(texto).match(/^Status:\s*(.+)$/i);

        if (statusLinha) return seloStatus(statusLinha[1]);

        const situacoes = {
            "Ativo": ["sucesso", "Ativo"],
            "Desativado": ["neutro", "Desativado"],
            "Situacao nao informada": ["alerta", "Situação não informada"]
        };

        if (situacoes[texto]) {
            const [tipo, rotulo] = situacoes[texto];
            return seloStatus(rotulo, tipo);
        }

        const meta = String(texto).match(/^([^:]{2,22}):\s+(.+)$/);

        if (meta && meta[2].length <= 80 && meta[1].split(/\s+/).length <= 4) {
            const linha = elemento("p", null, "meta");
            linha.append(elemento("span", meta[1], "meta-rotulo"));
            linha.append(elemento("span", meta[2], "meta-valor"));
            return linha;
        }

        return elemento("p", texto, "card-texto");
    }

    function card(titulo, linhas = [], foto = "") {
        const item = elemento("article", null, "card");

        if (foto) {
            try {
                const url = new URL(foto, location.origin);

                if (["http:", "https:"].includes(url.protocol)) {
                    const img = elemento("img");
                    img.src = url.href;
                    img.alt = titulo;
                    img.loading = "lazy";
                    img.addEventListener("error", () => img.remove());
                    item.append(img);
                }
            } catch {}
        }

        const corpo = elemento("div", null, "card-corpo");
        corpo.append(elemento("h3", titulo));

        linhas.forEach(linha => {
            if (linha) corpo.append(linhaCard(linha));
        });

        item.append(corpo, elemento("div", null, "card-acoes"));
        return item;
    }

    function acoes(item) {
        return item.querySelector(".card-acoes") || item;
    }

    function rotuloEnergia(valor) {
        const mapa = {
            baixo: "Calmo e tranquilo",
            medio: "Moderado",
            alto: "Ativo e aventureiro"
        };

        if (!valor) return "Não informada";

        return mapa[chaveStatus(valor)] || valor;
    }

    const paises = {
        "united states": "Estados Unidos",
        "usa": "Estados Unidos",
        "u.s.": "Estados Unidos",
        "england": "Inglaterra",
        "scotland": "Escócia",
        "wales": "País de Gales",
        "ireland": "Irlanda",
        "northern ireland": "Irlanda do Norte",
        "great britain": "Grã-Bretanha",
        "united kingdom": "Reino Unido",
        "uk": "Reino Unido",
        "germany": "Alemanha",
        "france": "França",
        "hungary": "Hungria",
        "netherlands": "Países Baixos",
        "holland": "Holanda",
        "belgium": "Bélgica",
        "switzerland": "Suíça",
        "italy": "Itália",
        "spain": "Espanha",
        "portugal": "Portugal",
        "australia": "Austrália",
        "canada": "Canadá",
        "japan": "Japão",
        "china": "China",
        "russia": "Rússia",
        "mexico": "México",
        "brazil": "Brasil",
        "egypt": "Egito",
        "israel": "Israel",
        "korea": "Coreia",
        "south korea": "Coreia do Sul",
        "thailand": "Tailândia",
        "turkey": "Turquia",
        "poland": "Polônia",
        "sweden": "Suécia",
        "norway": "Noruega",
        "finland": "Finlândia",
        "denmark": "Dinamarca",
        "greece": "Grécia",
        "tibet": "Tibete",
        "malta": "Malta",
        "madagascar": "Madagascar",
        "peru": "Peru",
        "argentina": "Argentina",
        "cuba": "Cuba",
        "afghanistan": "Afeganistão",
        "iran": "Irã",
        "iraq": "Iraque",
        "africa": "África",
        "central africa": "África Central",
        "south africa": "África do Sul",
        "iceland": "Islândia",
        "new zealand": "Nova Zelândia",
        "croatia": "Croácia",
        "romania": "Romênia",
        "czech republic": "República Tcheca",
        "czechia": "Tchéquia",
        "austria": "Áustria",
        "india": "Índia",
        "indonesia": "Indonésia",
        "philippines": "Filipinas",
        "vietnam": "Vietnã",
        "morocco": "Marrocos",
        "ethiopia": "Etiópia",
        "kenya": "Quênia",
        "chile": "Chile",
        "colombia": "Colômbia",
        "europe": "Europa",
        "asia": "Ásia",
        "middle east": "Oriente Médio",
        "mediterranean": "Mediterrâneo",
        "north america": "América do Norte",
        "south america": "América do Sul",
        "central america": "América Central"
    };

    const temperamentos = {
        "active": "ativo",
        "adaptable": "adaptável",
        "adventurous": "aventureiro",
        "affectionate": "afetuoso",
        "aggressive": "agressivo",
        "agile": "ágil",
        "alert": "alerta",
        "aloof": "reservado",
        "amiable": "amável",
        "athletic": "atlético",
        "attentive": "atento",
        "brave": "corajoso",
        "bright": "esperto",
        "calm": "calmo",
        "cat friendly": "convive com gatos",
        "cat-friendly": "convive com gatos",
        "cautious": "cauteloso",
        "cheerful": "alegre",
        "clever": "esperto",
        "clownish": "brincalhão",
        "companionable": "companheiro",
        "composed": "equilibrado",
        "confident": "confiante",
        "cooperative": "cooperativo",
        "courageous": "corajoso",
        "curious": "curioso",
        "demanding": "exigente",
        "dependent": "apegado",
        "devoted": "dedicado",
        "dignified": "digno",
        "docile": "dócil",
        "dog friendly": "convive com cães",
        "dog-friendly": "convive com cães",
        "dominant": "dominante",
        "dutiful": "obediente",
        "eager": "entusiasmado",
        "eager to please": "gosta de agradar",
        "easy going": "tranquilo",
        "easygoing": "tranquilo",
        "energetic": "enérgico",
        "even tempered": "de temperamento estável",
        "excitable": "agitado",
        "extroverted": "extrovertido",
        "faithful": "fiel",
        "fearless": "destemido",
        "friendly": "amigável",
        "fun-loving": "brincalhão",
        "gentle": "gentil",
        "good-natured": "de boa índole",
        "happy": "feliz",
        "hardworking": "trabalhador",
        "hard-working": "trabalhador",
        "independent": "independente",
        "intelligent": "inteligente",
        "interactive": "interativo",
        "kind": "bondoso",
        "lively": "vivaz",
        "lovable": "adorável",
        "loving": "carinhoso",
        "loyal": "leal",
        "merry": "alegre",
        "mischievous": "travesso",
        "obedient": "obediente",
        "outgoing": "sociável",
        "patient": "paciente",
        "playful": "brincalhão",
        "protective": "protetor",
        "quiet": "quieto",
        "reliable": "confiável",
        "reserved": "reservado",
        "respectful": "respeitoso",
        "responsive": "responsivo",
        "sedate": "tranquilo",
        "sensitive": "sensível",
        "shy": "tímido",
        "smart": "inteligente",
        "social": "sociável",
        "sociable": "sociável",
        "stubborn": "teimoso",
        "sweet": "doce",
        "sweet-tempered": "de temperamento dócil",
        "talkative": "falante",
        "tenacious": "persistente",
        "territorial": "territorial",
        "tolerant": "tolerante",
        "trainable": "fácil de treinar",
        "vigilant": "vigilante",
        "vocal": "vocal",
        "watchful": "atento",
        "willful": "determinado",
        "wilful": "determinado",
        "work-focused": "focado no trabalho",
        "people-oriented": "voltado às pessoas"
    };

    function traduzirTermos(texto, mapa) {
        const original = String(texto || "").trim();

        if (!original || chaveStatus(original) === "nao informado") {
            return "Não informado";
        }

        return original.split(",").map(parte => {
            const limpo = parte.trim();

            if (!limpo) return "";

            return mapa[chaveStatus(limpo)] || limpo;
        }).filter(Boolean).join(", ");
    }

    function traduzirOrigem(texto) {
        return traduzirTermos(texto, paises);
    }

    function traduzirTemperamento(texto) {
        return traduzirTermos(texto, temperamentos);
    }

    function traduzirExpectativa(texto) {
        const original = String(texto || "").trim();

        if (!original || chaveStatus(original) === "nao informado") {
            return "";
        }

        return original
            .replace(/\byears\b/gi, "anos")
            .replace(/\byear\b/gi, "ano");
    }

    function petCard(pet) {
        return card(pet.nome || "Animal", [
            "Espécie: " + pet.especie,
            "Raça: " + pet.raca,
            "Porte: " + (pet.porte || "Não informado"),
            "Energia: " + rotuloEnergia(pet.energia),
            "Idade: " + (pet.idade == null
                ? "Não informada" : pet.idade + " meses"),
            pet.descricao || pet.personalidade,
            pet.localizacao ? "Local: " + pet.localizacao : "",
            pet.status ? "Status: " + pet.status : ""
        ], pet.foto_url || pet.foto);
    }

    function animalCard(animal) {
        return card(animal.raca || "Raça não informada", [
            animal.tipo,
            "Origem: " + traduzirOrigem(animal.origem),
            "Temperamento: " + traduzirTemperamento(animal.temperamento),
            "Expectativa de vida: " +
                (traduzirExpectativa(animal.expectativaVida) || "Não informada")
        ], animal.imagem);
    }

    async function buscarCatalogo() {
        const lista = await api(
            "/Animais/catalogo?quantidade=15",
            { auth: false }
        );

        return {
            lista: Array.isArray(lista) ? lista : [],
            parcial: false
        };
    }

    function ligarCatalogo(ids, criarCard) {
        let catalogo = [];
        let carregando = false;
        let novaTentativa = 0;

        function filtrar() {
            const filtro = $(ids.filtro).value;
            const lista = catalogo.filter(item =>
                filtro === "todos" ||
                String(item.tipo).toLowerCase() === filtro
            );

            renderizar(ids.grade, lista, criarCard);
        }

        async function carregar(silencioso) {
            if (carregando) return;
            if (silencioso && Date.now() < novaTentativa) return;

            const botao = $(ids.botao);
            carregando = true;

            if (!silencioso) {
                botao.disabled = true;
                $(ids.grade).replaceChildren(
                    elemento("p", "Carregando animais...", "vazio")
                );
            }

            try {
                const resultado = await buscarCatalogo();
                novaTentativa = 0;
                catalogo = resultado.lista;
                filtrar();
            } catch (erro) {
                novaTentativa = Date.now() + 60000;
                if (!silencioso || !catalogo.length) {
                    $(ids.grade).replaceChildren(elemento(
                        "p",
                        erro.message,
                        "vazio vazio-erro"
                    ));
                    mensagem(erro.message, true);
                }
            } finally {
                carregando = false;

                if (!silencioso) botao.disabled = false;
            }
        }

        $(ids.filtro).addEventListener("change", filtrar);
        $(ids.botao).addEventListener("click", () => carregar(false));
        carregar(false);

        setInterval(() => {
            if (document.visibilityState === "visible") {
                carregar(true);
            }
        }, 15000);

        return {
            atualizar() {
                if (catalogo.length) filtrar();
            }
        };
    }

    return {
        $, api, sessao, sair, salvarSessao, painel, proteger,
        mensagem, pedirTexto, confirmar, confirmarIrreversivel,
        elemento, card, botao, formulario, renderizar,
        carregar, status, seloStatus, petCard, animalCard, normalizarUsuario, acoes,
        buscarCatalogo, ligarCatalogo, traduzirTemperamento,
        traduzirOrigem, traduzirExpectativa
    };
})();