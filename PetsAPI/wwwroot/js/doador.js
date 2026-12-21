if (TP.proteger("doador")) {
    iniciarDoador();
}

function iniciarDoador() {
    const RACA_SRD = "Sem raça definida (SRD)";
    const RACA_OUTRA = "Outra raça";
    const FALLBACK = {
        cachorro: [
            "Australian Shepherd",
            "Beagle",
            "Border Collie",
            "Boxer",
            "Bulldog",
            "Chihuahua",
            "Cocker Spaniel",
            "Dachshund",
            "Doberman Pinscher",
            "French Bulldog",
            "German Shepherd",
            "Golden Retriever",
            "Labrador Retriever",
            "Maltese",
            "Poodle",
            "Pug",
            "Rottweiler",
            "Shih Tzu",
            "Siberian Husky",
            "Yorkshire Terrier"
        ],
        gato: [
            "Abyssinian",
            "American Shorthair",
            "Bengal",
            "Birman",
            "British Shorthair",
            "Exotic Shorthair",
            "Maine Coon",
            "Norwegian Forest Cat",
            "Oriental Shorthair",
            "Persian",
            "Ragdoll",
            "Russian Blue",
            "Savannah",
            "Scottish Fold",
            "Siamese",
            "Sphynx"
        ]
    };

    let editando = null;
    let geracao = 0;
    let pedidoRacas = 0;
    let opcoes = [];
    let visiveis = [];
    let indiceAtivo = 0;
    let valorConfirmado = "";
    const cacheRacas = { cachorro: null, gato: null };

    const form = TP.$("petForm");
    const buscaRaca = TP.$("racaBusca");
    const listaRaca = TP.$("racaLista");
    const campoRaca = form.elements.namedItem("raca");
    const outraRaca = TP.$("campoOutraRaca");
    const nomeOutraRaca = TP.$("racaOutra");
    const avisoRacas = TP.$("avisoRacas");

    const TIPOS_FOTO = ["image/jpeg", "image/jpg", "image/png", "image/webp"];
    const EXTENSOES_FOTO = [".jpg", ".jpeg", ".png", ".webp"];
    const LIMITE_FOTO = 5 * 1024 * 1024;
    const MSG_FOTO_OBRIGATORIA = "Selecione uma foto do animal para continuar.";
    let previewLocal = "";

    function fotoExistenteValida(pet) {
        const url = String(pet?.foto_url || pet?.foto || "").trim();

        if (!url) return "";
        if (url.toLowerCase().includes("thunderpets (4) (1).png")) return "";

        return url;
    }

    function extensaoArquivo(nome) {
        const texto = String(nome || "");
        const ponto = texto.lastIndexOf(".");
        return ponto >= 0 ? texto.slice(ponto).toLowerCase() : "";
    }

    function validarArquivoFoto(arquivo) {
        if (!arquivo) {
            return { ok: false, mensagem: MSG_FOTO_OBRIGATORIA };
        }

        const tipo = String(arquivo.type || "").toLowerCase();
        const extensao = extensaoArquivo(arquivo.name);
        const tipoAceito = !tipo || TIPOS_FOTO.includes(tipo);
        const extensaoAceita = EXTENSOES_FOTO.includes(extensao);

        if (!tipoAceito || !extensaoAceita) {
            return {
                ok: false,
                mensagem: "Selecione uma imagem JPG, PNG ou WEBP."
            };
        }

        if (arquivo.size > LIMITE_FOTO) {
            return { ok: false, mensagem: "A foto deve ter ate 5 MB." };
        }

        return { ok: true };
    }

    function limparPreviewLocal() {
        if (!previewLocal) return;
        URL.revokeObjectURL(previewLocal);
        previewLocal = "";
    }

    function mostrarPreview(origem) {
        const preview = TP.$("previewFoto");

        if (!preview) return;

        if (!origem) {
            preview.removeAttribute("src");
            preview.hidden = true;
            return;
        }

        preview.src = origem;
        preview.hidden = false;
    }

    function atualizarNomeFoto() {
        const destino = document.getElementById("nomeFoto");

        if (!destino) return;

        const arquivo = TP.$("foto").files[0];
        destino.textContent = arquivo
            ? arquivo.name
            : "Nenhum arquivo selecionado";
    }

    function atualizarFotoSelecionada() {
        const arquivo = TP.$("foto").files[0];
        atualizarNomeFoto();
        limparPreviewLocal();

        if (!arquivo) {
            mostrarPreview(fotoExistenteValida(editando));
            return;
        }

        const validacao = validarArquivoFoto(arquivo);

        if (!validacao.ok) {
            TP.$("foto").value = "";
            atualizarNomeFoto();
            mostrarPreview(fotoExistenteValida(editando));
            TP.mensagem(validacao.mensagem, true);
            return;
        }

        previewLocal = URL.createObjectURL(arquivo);
        mostrarPreview(previewLocal);
        TP.mensagem("");
    }

    TP.$("foto").addEventListener("change", atualizarFotoSelecionada);

    function normalizarEnergia(energia) {
        const mapa = {
            "calmo-caseiro": "baixo",
            "moderado": "medio",
            "ativo-aventurado": "alto"
        };

        return mapa[energia] || energia;
    }

    function normalizar(texto) {
        return String(texto || "")
            .trim()
            .toLocaleLowerCase("pt-BR")
            .normalize("NFD")
            .replace(/\p{M}/gu, "");
    }

    function ehSrd(nome) {
        const chave = normalizar(nome);
        return chave === normalizar(RACA_SRD) ||
            chave === "srd" ||
            chave === "sem raca definida" ||
            chave === "sem raca definida (srd)";
    }

    function racaEquivalente(a, b) {
        if (ehSrd(a) && ehSrd(b)) return true;
        return normalizar(a) === normalizar(b);
    }

    function montarLista(nomes) {
        const vistos = new Set();
        const racas = [];

        nomes.forEach(nome => {
            const limpo = String(nome || "").trim();
            const chave = normalizar(limpo);

            if (
                !limpo ||
                chave === normalizar(RACA_SRD) ||
                chave === normalizar(RACA_OUTRA) ||
                vistos.has(chave)
            ) {
                return;
            }

            vistos.add(chave);
            racas.push(limpo);
        });

        racas.sort((a, b) => a.localeCompare(b, "pt-BR", { sensitivity: "base" }));
        return [RACA_SRD, RACA_OUTRA, ...racas];
    }

    function extrairNomes(lista) {
        const origem = Array.isArray(lista)
            ? lista
            : Array.isArray(lista?.racas)
                ? lista.racas
                : [];

        return origem.map(item => {
            if (typeof item === "string") return item;
            if (item && typeof item === "object") {
                return item.nome || item.name || item.raca || "";
            }
            return "";
        });
    }

    function filtrar(filtro) {
        const consulta = normalizar(filtro);
        const racas = opcoes.filter(item => item !== RACA_SRD && item !== RACA_OUTRA);
        const encontradas = consulta
            ? racas.filter(item => normalizar(item).includes(consulta))
            : racas;
        const especiais = [RACA_SRD, RACA_OUTRA].filter(item =>
            opcoes.includes(item) &&
            (!consulta || normalizar(item).includes(consulta))
        );

        if (
            consulta &&
            !encontradas.length &&
            opcoes.includes(RACA_OUTRA) &&
            !especiais.includes(RACA_OUTRA)
        ) {
            especiais.push(RACA_OUTRA);
        }

        return [...especiais, ...encontradas];
    }

    function buscarExato(texto) {
        const chave = normalizar(texto);
        if (!chave) return "";
        return opcoes.find(item => normalizar(item) === chave) || "";
    }

    function filtroAoAbrir() {
        const texto = buscaRaca.value.trim();
        if (!texto) return "";
        if (valorConfirmado && normalizar(texto) === normalizar(valorConfirmado)) {
            return "";
        }
        return texto;
    }

    function itemVazio(texto) {
        const item = document.createElement("li");
        item.className = "combo-raca-vazio";
        item.textContent = texto;
        return item;
    }

    function fecharLista() {
        listaRaca.hidden = true;
        buscaRaca.setAttribute("aria-expanded", "false");
        buscaRaca.removeAttribute("aria-activedescendant");
    }

    function pintar() {
        const itens = [...listaRaca.querySelectorAll("[role='option']")];

        if (!itens.length) {
            buscaRaca.removeAttribute("aria-activedescendant");
            return;
        }

        if (indiceAtivo >= itens.length) indiceAtivo = 0;

        itens.forEach((item, indice) => {
            const ativo = indice === indiceAtivo;
            item.classList.toggle("ativo", ativo);
            item.setAttribute("aria-selected", ativo ? "true" : "false");
            if (!ativo) return;

            buscaRaca.setAttribute("aria-activedescendant", item.id);
            const limite = listaRaca.getBoundingClientRect();
            const caixa = item.getBoundingClientRect();

            if (caixa.bottom > limite.bottom) {
                listaRaca.scrollTop += caixa.bottom - limite.bottom;
            } else if (caixa.top < limite.top) {
                listaRaca.scrollTop -= limite.top - caixa.top;
            }
        });
    }

    function abrirLista(filtro) {
        visiveis = filtrar(filtro);
        listaRaca.replaceChildren();

        if (!opcoes.length) {
            listaRaca.append(itemVazio("Carregando raças..."));
        } else if (!visiveis.length) {
            listaRaca.append(itemVazio("Nenhuma raça encontrada"));
        } else {
            visiveis.forEach((nome, indice) => {
                const item = document.createElement("li");
                item.id = "racaOpcao-" + indice;
                item.setAttribute("role", "option");
                item.dataset.raca = nome;
                item.textContent = nome;
                listaRaca.append(item);
            });
        }

        const selecionado = visiveis.findIndex(item =>
            valorConfirmado && normalizar(item) === normalizar(valorConfirmado)
        );
        indiceAtivo = selecionado >= 0 ? selecionado : 0;
        listaRaca.hidden = false;
        buscaRaca.setAttribute("aria-expanded", "true");
        pintar();
    }

    function mover(delta) {
        if (!visiveis.length) return;
        indiceAtivo = Math.max(0, Math.min(visiveis.length - 1, indiceAtivo + delta));
        pintar();
    }

    function mostrarOutra(visivel) {
        outraRaca.hidden = !visivel;
        nomeOutraRaca.disabled = !visivel;
        nomeOutraRaca.required = visivel;

        if (!visivel) nomeOutraRaca.value = "";
    }

    function confirmarRaca(nome, focar) {
        buscaRaca.setCustomValidity("");

        if (!nome) {
            valorConfirmado = "";
            buscaRaca.value = "";
            campoRaca.value = "";
            mostrarOutra(false);
            fecharLista();
            return;
        }

        if (nome === RACA_OUTRA) {
            valorConfirmado = RACA_OUTRA;
            buscaRaca.value = RACA_OUTRA;
            mostrarOutra(true);
            campoRaca.value = nomeOutraRaca.value.trim();
            fecharLista();
            if (focar) nomeOutraRaca.focus();
            return;
        }

        valorConfirmado = nome;
        buscaRaca.value = nome;
        campoRaca.value = nome;
        mostrarOutra(false);
        fecharLista();
    }

    function aplicarRacaSalva(raca) {
        const nome = String(raca || "").trim();

        if (!nome || normalizar(nome) === "nao informado") {
            confirmarRaca("");
            return;
        }

        if (ehSrd(nome)) {
            confirmarRaca(RACA_SRD);
            campoRaca.value = nome;
            return;
        }

        const exato = opcoes.find(item =>
            item !== RACA_OUTRA && normalizar(item) === normalizar(nome)
        );

        if (exato) {
            confirmarRaca(exato);
            campoRaca.value = nome;
            return;
        }

        opcoes = montarLista([...opcoes, nome]);
        confirmarRaca(nome);
        campoRaca.value = nome;
    }

    function definirOpcoes(lista, fallback) {
        opcoes = lista;
        avisoRacas.hidden = !fallback;
        avisoRacas.textContent = fallback
            ? "Não foi possível carregar todas as raças. Escolha uma raça comum, SRD ou informe outra."
            : "";

        if (!listaRaca.hidden) abrirLista(filtroAoAbrir());
    }

    async function carregarRacas(especie) {
        const pedido = ++pedidoRacas;
        const chave = String(especie || "").toLowerCase() === "gato" ? "gato" : "cachorro";

        try {
            if (!cacheRacas[chave]) {
                const resposta = await TP.api(
                    "/Animais/racas?especie=" + encodeURIComponent(chave)
                );

                if (pedido !== pedidoRacas) return;

                const nomes = extrairNomes(resposta);
                if (!nomes.length) throw new Error("Lista de raças vazia.");
                cacheRacas[chave] = montarLista(nomes);
            }

            if (pedido !== pedidoRacas) return;
            definirOpcoes(cacheRacas[chave], false);
        } catch {
            if (pedido !== pedidoRacas) return;
            definirOpcoes(montarLista(FALLBACK[chave]), true);
        }
    }

    function resolverRaca() {
        const digitado = buscaRaca.value.trim();
        const exato = buscarExato(digitado);

        if (exato && exato !== RACA_OUTRA) return exato;

        const outra = exato === RACA_OUTRA ||
            (valorConfirmado === RACA_OUTRA &&
                normalizar(digitado) === normalizar(RACA_OUTRA));

        if (!outra) return "";

        const nome = nomeOutraRaca.value.trim();
        if (!nome || normalizar(nome) === normalizar(RACA_OUTRA)) return "";
        return nome;
    }

    buscaRaca.addEventListener("focus", () => {
        abrirLista(filtroAoAbrir());
    });

    buscaRaca.addEventListener("click", () => {
        if (listaRaca.hidden) abrirLista(filtroAoAbrir());
    });

    buscaRaca.addEventListener("input", () => {
        buscaRaca.setCustomValidity("");
        abrirLista(buscaRaca.value.trim());
    });

    buscaRaca.addEventListener("keydown", evento => {
        if (evento.key === "ArrowDown") {
            evento.preventDefault();
            if (listaRaca.hidden) abrirLista(filtroAoAbrir());
            else mover(1);
            return;
        }

        if (evento.key === "ArrowUp") {
            evento.preventDefault();
            if (listaRaca.hidden) abrirLista(filtroAoAbrir());
            else mover(-1);
            return;
        }

        if (evento.key === "Home" && !listaRaca.hidden) {
            evento.preventDefault();
            indiceAtivo = 0;
            pintar();
            return;
        }

        if (evento.key === "End" && !listaRaca.hidden) {
            evento.preventDefault();
            indiceAtivo = Math.max(0, visiveis.length - 1);
            pintar();
            return;
        }

        if (evento.key === "Enter" && !listaRaca.hidden) {
            evento.preventDefault();
            const nome = visiveis[indiceAtivo];
            if (nome) confirmarRaca(nome, true);
            return;
        }

        if (evento.key === "Escape") {
            evento.preventDefault();
            buscaRaca.value = valorConfirmado;
            fecharLista();
        }
    });

    buscaRaca.addEventListener("blur", () => {
        window.setTimeout(() => {
            if (listaRaca.contains(document.activeElement)) return;

            const exato = buscarExato(buscaRaca.value);
            fecharLista();

            if (exato) {
                confirmarRaca(exato, false);
                return;
            }

            buscaRaca.value = valorConfirmado;
        }, 0);
    });

    listaRaca.addEventListener("pointerdown", evento => {
        evento.preventDefault();
    });

    listaRaca.addEventListener("click", evento => {
        const opcao = evento.target.closest("[role='option']");
        if (!opcao) return;
        confirmarRaca(opcao.dataset.raca || "", true);
    });

    nomeOutraRaca.addEventListener("input", () => {
        nomeOutraRaca.setCustomValidity("");
        if (valorConfirmado === RACA_OUTRA) {
            campoRaca.value = nomeOutraRaca.value.trim();
        }
    });

    form.elements.namedItem("especie").addEventListener("change", () => {
        confirmarRaca("");
        carregarRacas(form.elements.namedItem("especie").value);
    });

    function limpar() {
        geracao += 1;
        editando = null;
        form.reset();
        limparPreviewLocal();
        atualizarNomeFoto();
        mostrarPreview("");
        TP.$("tituloFormulario").textContent = "Cadastrar animal";
        TP.$("cancelarEdicao").hidden = true;
        confirmarRaca("");
        carregarRacas("cachorro");
    }

    TP.$("cancelarEdicao").addEventListener("click", limpar);

    async function editar(pet) {
        const atual = ++geracao;
        editando = pet;

        const campos = [
            "nome", "idade",
            "porte", "personalidade", "descricao", "localizacao"
        ];

        campos.forEach(campo => {
            form.elements.namedItem(campo).value = pet[campo] ?? "";
        });

        const especie = String(pet.especie || "").toLowerCase() === "gato"
            ? "gato"
            : "cachorro";

        form.elements.namedItem("especie").value = especie;
        form.elements.namedItem("energia").value =
            normalizarEnergia(pet.energia);

        TP.$("foto").value = "";
        limparPreviewLocal();
        atualizarNomeFoto();
        mostrarPreview(fotoExistenteValida(pet));
        TP.$("tituloFormulario").textContent = "Editar " + pet.nome;
        TP.$("cancelarEdicao").hidden = false;
        form.scrollIntoView({ behavior: "smooth" });

        await carregarRacas(especie);

        if (atual !== geracao || editando?.id !== pet.id) return;
        if (form.elements.namedItem("especie").value !== especie) return;

        aplicarRacaSalva(pet.raca);
    }

    function carregarPets() {
        return TP.carregar("meusPets", "/Pets/meus", pet => {
            const item = TP.petCard(pet);

            if (!pet.adotado && TP.status(pet) !== "adotado") {
                TP.acoes(item).append(
                    TP.botao("Editar", () => editar(pet)),
                    TP.botao("Excluir", async () => {
                        const ok = await TP.confirmarIrreversivel({
                            titulo: "Excluir animal",
                            mensagem: "Excluir " + pet.nome + "? Esta ação não poderá ser desfeita.",
                            confirmar: "Excluir"
                        });

                        if (!ok) return;

                        await TP.api("/Pets/" + pet.id, {
                            method: "DELETE"
                        });

                        if (editando?.id === pet.id) limpar();

                        TP.mensagem("Animal excluído.");
                        await carregarPets();
                    }, "btn-vermelho")
                );
            }

            return item;
        });
    }

    function carregarSolicitacoes() {
        return TP.carregar(
            "solicitacoes",
            "/Adocao/meus-pets",
            item => TP.card(
                item.nomePet || item.pet?.nome || "Animal",
                [
                    "Interessado: " + (item.nomeAdotante || "Adotante"),
                    "Status: " + item.status
                ],
                item.fotoPet
            )
        );
    }

    TP.formulario("petForm", async dados => {
        const arquivo = TP.$("foto").files[0];

        let fotoUrl = fotoExistenteValida(editando);

        if (arquivo) {
            const validacao = validarArquivoFoto(arquivo);

            if (!validacao.ok) {
                throw new Error(validacao.mensagem);
            }

            const upload = new FormData();
            upload.append("foto", arquivo);

            const resultado = await TP.api("/Pets/upload", {
                method: "POST",
                body: upload
            });

            fotoUrl = resultado?.foto_url || resultado?.url || "";
        }

        if (!fotoUrl) {
            throw new Error(MSG_FOTO_OBRIGATORIA);
        }

        let raca = resolverRaca();

        if (normalizar(buscaRaca.value) === normalizar(RACA_OUTRA)) {
            if (!raca) throw new Error("Informe o nome da raça.");
        } else if (!raca) {
            throw new Error("Selecione a raça.");
        }

        const racaOriginal = String(editando?.raca || "").trim();
        if (racaOriginal && racaEquivalente(raca, racaOriginal)) {
            raca = racaOriginal;
        }

        if (!dados.get("especie")) {
            throw new Error("Selecione a espécie do animal.");
        }

        if (!dados.get("porte") || !dados.get("energia")) {
            throw new Error("Selecione o porte e a energia.");
        }

        campoRaca.value = raca;

        const pet = {
            nome: dados.get("nome").trim(),
            especie: dados.get("especie"),
            raca,
            idade: dados.get("idade") === ""
                ? null : Number(dados.get("idade")),
            porte: dados.get("porte"),
            energia: dados.get("energia"),
            personalidade: dados.get("personalidade").trim(),
            descricao: dados.get("descricao").trim(),
            localizacao: dados.get("localizacao").trim(),
            foto_url: fotoUrl,
            beneficioEmocional: editando?.beneficioEmocional ?? null,
            caracteristicas_positivas: editando?.caracteristicas_positivas || "",
            saude: editando?.saude || "",
            cuidados: editando?.cuidados || "",
            historia: editando?.historia || "",
            casaIdeal: editando?.casaIdeal || "",
            vacinado: editando?.vacinado ?? null,
            vermifugado: editando?.vermifugado ?? null,
            castrado: editando?.castrado ?? null,
            necessidadesEspeciais: editando?.necessidadesEspeciais ?? null
        };

        await TP.api(
            editando ? "/Pets/" + editando.id : "/Pets",
            {
                method: editando ? "PUT" : "POST",
                body: pet
            }
        );

        limpar();

        TP.mensagem("Animal salvo. Aguarde a avaliação do mediador.");

        await carregarPets();
    });

    carregarRacas("cachorro");
    carregarPets();
    carregarSolicitacoes();
}
