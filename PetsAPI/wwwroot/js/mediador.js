const mediador = TP.proteger("mediador");

if (mediador) {
    iniciarMediador(mediador);
}

function iniciarMediador(mediador) {
    let usuarios = null;
    let pets = null;
    let solicitacoes = null;
    let catalogoPainel = null;

    function atualizarEstatisticas() {
        const lista = [
            ["Usuários ativos", usuarios
                ? usuarios.filter(u => u.ativo === true).length
                : "Indisponível"],

            ["Pets cadastrados", pets?.length ?? "Indisponível"],

            ["Pets pendentes", pets
                ? pets.filter(p => TP.status(p) === "pendente").length
                : "Indisponível"],

            ["Adoções realizadas", pets
                ? pets.filter(p => p.adotado || TP.status(p) === "adotado").length
                : "Indisponível"],

            ["Solicitações pendentes", solicitacoes?.length ?? "Indisponível"]
        ];

        TP.renderizar("estatisticas", lista, item =>
            TP.card(String(item[1]), [item[0]])
        );
    }

    async function carregarUsuarios() {
        const resultado = await TP.carregar(
            "usuarios",
            "/Usuarios",
            dados => {
                const usuario = TP.normalizarUsuario(dados);

                const item = TP.card(usuario.nome, [
                    usuario.email,
                    "Perfil: " + usuario.role,
                    usuario.ativo === true
                        ? "Ativo"
                        : usuario.ativo === false
                            ? "Desativado" : "Situacao nao informada"
                ]);

                if (
                    Number.isInteger(usuario.id) &&
                    usuario.id > 0 &&
                    usuario.id !== mediador.id &&
                    usuario.email.toLowerCase() !== mediador.email.toLowerCase() &&
                    usuario.role !== "mediador" &&
                    usuario.ativo === true
                ) {
                    TP.acoes(item).append(TP.botao("Desativar", async () => {
                        const ok = await TP.confirmarIrreversivel({
                            titulo: "Desativar usuário",
                            mensagem: "Desativar " + usuario.nome + "? Esta ação impede o acesso da conta.",
                            confirmar: "Desativar"
                        });

                        if (!ok) return;

                        await TP.api("/Usuarios/" + usuario.id, {
                            method: "DELETE"
                        });

                        TP.mensagem("Usuario desativado.");

                        await carregarUsuarios();
                    }, "btn-vermelho"));
                }

                return item;
            }
        );

        usuarios = Array.isArray(resultado)
            ? resultado.map(TP.normalizarUsuario)
            : null;

        atualizarEstatisticas();
    }

    let filtroStatus = "todos";

    function petVisivel(pet) {
        if (filtroStatus === "todos") return true;

        if (filtroStatus === "adotado") {
            return pet.adotado || TP.status(pet) === "adotado";
        }

        return !pet.adotado && TP.status(pet) === filtroStatus;
    }

    function cardPet(pet) {
        const item = TP.petCard(pet);

        async function avaliar(status, disponibilizar = false) {
            await TP.api("/Pets/" + pet.id + "/avaliar", {
                method: "PATCH",
                body: { status, disponibilizar }
            });

            TP.mensagem(disponibilizar
                ? "Animal aprovado e disponível para adoção."
                : "Animal avaliado.");
            await carregarPets();
        }

        const adotado = pet.adotado || TP.status(pet) === "adotado";
        const statusPet = TP.status(pet);

        if (statusPet === "pendente" && !adotado) {
            TP.acoes(item).append(
                TP.botao("Aprovar", () => avaliar("aprovado"), "btn-verde"),
                TP.botao(
                    "Aprovar e disponibilizar",
                    () => avaliar("aprovado", true),
                    "btn-verde"
                ),
                TP.botao("Rejeitar", async () => {
                    const ok = await TP.confirmarIrreversivel({
                        titulo: "Rejeitar animal",
                        mensagem: "Rejeitar este animal? Ele não ficará disponível para adoção.",
                        confirmar: "Rejeitar"
                    });

                    if (ok) await avaliar("rejeitado");
                }, "btn-vermelho")
            );
        }

        if (!adotado) {
            TP.acoes(item).append(TP.botao("Excluir", async () => {
                const ok = await TP.confirmarIrreversivel({
                    titulo: "Excluir animal",
                    mensagem: "Excluir " + pet.nome + "? Esta ação não poderá ser desfeita.",
                    confirmar: "Excluir"
                });

                if (!ok) return;

                await TP.api("/Pets/" + pet.id, {
                    method: "DELETE"
                });

                TP.mensagem("Animal excluído.");
                await carregarPets();
            }, "btn-vermelho"));
        }

        return item;
    }

    function desenharPets() {
        TP.renderizar(
            "pets",
            Array.isArray(pets) ? pets.filter(petVisivel) : pets,
            cardPet
        );
    }

    async function carregarPets() {
        try {
            const resultado = await TP.api("/Pets/todos");
            pets = Array.isArray(resultado) ? resultado : null;
            desenharPets();
            catalogoPainel?.atualizar();
        } catch (erro) {
            pets = null;
            TP.$("pets").replaceChildren(
                TP.elemento("p", erro.message, "vazio vazio-erro")
            );
        }

        atualizarEstatisticas();
    }

    TP.$("filtroPets").addEventListener("change", () => {
        filtroStatus = TP.$("filtroPets").value;

        if (Array.isArray(pets)) desenharPets();
    });

    async function carregarSolicitacoes() {
        const resultado = await TP.carregar(
            "solicitacoes",
            "/Adocao/pendentes",
            solicitacao => {
                const item = TP.card(
                    solicitacao.nomePet || solicitacao.pet?.nome || "Animal",
                    [
                        "Adotante: " + (solicitacao.nomeAdotante || "Não informado"),
                        solicitacao.motivacao,
                        "Status: " + solicitacao.status
                    ],
                    solicitacao.fotoPet
                );

                async function avaliar(status) {
                    const rejeitar = status === "rejeitada";
                    const ok = rejeitar
                        ? await TP.confirmarIrreversivel({
                            titulo: "Rejeitar solicitação",
                            mensagem: "Rejeitar esta solicitação de adoção?",
                            confirmar: "Rejeitar"
                        })
                        : await TP.confirmar({
                            titulo: "Aprovar adoção",
                            mensagem: "Confirmar avaliação da solicitação?",
                            confirmar: "Aprovar adoção",
                            classeConfirmar: "btn-verde"
                        });

                    if (!ok) return;

                    await TP.api(
                        "/Adocao/" + solicitacao.id + "/avaliar",
                        {
                            method: "PATCH",
                            body: {
                                status,
                                observacao: null
                            }
                        }
                    );

                    TP.mensagem("Solicitacao avaliada.");

                    await Promise.all([
                        carregarSolicitacoes(),
                        carregarPets()
                    ]);
                }

                TP.acoes(item).append(
                    TP.botao("Aprovar adoção", () => avaliar("aprovada"), "btn-verde"),
                    TP.botao("Rejeitar", () => avaliar("rejeitada"), "btn-vermelho")
                );

                return item;
            }
        );

        solicitacoes = Array.isArray(resultado) ? resultado : null;

        atualizarEstatisticas();
    }

    function carregarDepoimentos() {
        return TP.carregar(
            "depoimentos",
            "/Depoimentos/todos",
            depoimento => {
                const item = TP.card(
                    depoimento.nomeUsuario || "Usuário",
                    [
                        depoimento.comentario,
                        "Status: " + depoimento.status
                    ]
                );

                async function avaliar(status) {
                    await TP.api(
                        "/Depoimentos/" + depoimento.id + "/avaliar",
                        {
                            method: "PATCH",
                            body: { status }
                        }
                    );

                    TP.mensagem("Depoimento avaliado.");

                    await carregarDepoimentos();
                }

                if (TP.status(depoimento) === "pendente") {
                    TP.acoes(item).append(
                        TP.botao("Aprovar", () => avaliar("aprovado"), "btn-verde"),
                        TP.botao("Rejeitar", () => avaliar("rejeitado"), "btn-vermelho")
                    );
                }

                return item;
            }
        );
    }

    async function carregarTudo() {
        TP.$("atualizar").disabled = true;

        try {
            await Promise.all([
                carregarUsuarios(),
                carregarPets(),
                carregarSolicitacoes(),
                carregarDepoimentos()
            ]);
        } finally {
            TP.$("atualizar").disabled = false;
        }
    }

    function chaveCatalogo(animal) {
        const codigo = String(animal.codigoCatalogo || "").trim();

        if (codigo.startsWith("tp-catalogo:")) return codigo;

        const tipo = String(animal.tipo || "").trim().toLowerCase();
        const especie = tipo.startsWith("gat") ? "gato" : "cachorro";
        const id = String(animal.idExterno || "").trim();

        if (!id || /\s/.test(id)) return "";

        return "tp-catalogo:" + especie + ":" + id;
    }

    function codigoDoPet(pet) {
        if (pet?.codigoCatalogo) return pet.codigoCatalogo;

        const cuidados = String(pet?.cuidados || "");

        return cuidados.startsWith("tp-catalogo:") ? cuidados : "";
    }

    function petDaRaca(chave) {
        if (!chave || !Array.isArray(pets)) return null;

        return pets.find(pet => codigoDoPet(pet) === chave) || null;
    }

    function estadoRaca(animal) {
        const local = petDaRaca(chaveCatalogo(animal));
        const petIdBruto = Number(animal.petId);
        const petId = Number.isInteger(petIdBruto) && petIdBruto > 0
            ? petIdBruto
            : Number(local?.id) || 0;
        const temStatus = typeof animal.status === "string" &&
            animal.status !== "";
        const adotado = temStatus
            ? !!animal.adotado
            : !!(local?.adotado || (local && TP.status(local) === "adotado"));
        const status = temStatus
            ? String(animal.status).toLowerCase()
            : local ? TP.status(local) : "";

        return {
            petId,
            adotado,
            disponivel: petId > 0 && !adotado && status === "disponivel"
        };
    }

    function botaoCatalogo(texto, acao, classe, habilitado) {
        if (!habilitado) {
            const item = TP.elemento("button", texto, classe);
            item.type = "button";
            item.disabled = true;
            return item;
        }

        return TP.botao(texto, acao, classe);
    }

    function doadorParaRaca() {
        const lista = Array.isArray(usuarios) ? usuarios : [];
        const doadores = lista.filter(usuario =>
            usuario.ativo === true && usuario.role === "doador"
        );

        return doadores.find(usuario => usuario.id === 6)
            || doadores.find(usuario =>
                String(usuario.nome).trim().toLowerCase() === "lian doador flow")
            || doadores[0]
            || null;
    }

    function mesclarPet(atualizado) {
        if (!Array.isArray(pets) || !atualizado || typeof atualizado !== "object") {
            return;
        }

        const id = Number(atualizado.id);
        const indice = pets.findIndex(item => Number(item.id) === id);

        if (indice >= 0) {
            pets[indice] = { ...pets[indice], ...atualizado, id };
            return;
        }

        pets.unshift({ ...atualizado, id });
    }

    function pintarRaca(item, animal) {
        const estado = estadoRaca(animal);
        const corpo = item.querySelector(".card-corpo");
        let lugar = corpo.querySelector(".selo-raca");

        if (!lugar) {
            lugar = document.createElement("div");
            lugar.className = "selo-raca";
            corpo.append(lugar);
        }

        lugar.replaceChildren(TP.seloStatus(
            estado.disponivel ? "disponivel" : "indisponivel"
        ));

        const acoes = TP.acoes(item);
        acoes.replaceChildren(
            botaoCatalogo(
                "Tornar disponível",
                () => definirDisponibilidade(animal, item, true),
                "btn-verde",
                !estado.adotado && !estado.disponivel
            ),
            botaoCatalogo(
                "Tornar indisponível",
                () => definirDisponibilidade(animal, item, false),
                "btn-vermelho",
                !estado.adotado && estado.disponivel
            )
        );
    }

    async function definirDisponibilidade(animal, item, tornarDisponivel) {
        const chave = chaveCatalogo(animal);

        if (!chave) {
            throw new Error("Esta raça não pode ser publicada sem identificador.");
        }

        const estado = estadoRaca(animal);

        if (estado.adotado) {
            throw new Error(
                "Um animal adotado não pode voltar a ficar disponível."
            );
        }

        const destino = tornarDisponivel ? "disponivel" : "indisponivel";
        let pet;

        if (estado.petId) {
            if (estado.disponivel === tornarDisponivel) return;

            pet = await TP.api("/Pets/" + estado.petId + "/disponibilidade", {
                method: "PATCH",
                body: { status: destino }
            });
        } else if (tornarDisponivel) {
            const doador = doadorParaRaca();
            const responsavelId = doador?.id
                || (!Array.isArray(usuarios) ? 6 : 0);

            if (!responsavelId) {
                throw new Error("Nenhum doador ativo para publicar a raça.");
            }

            const especie = chave.startsWith("tp-catalogo:gato:")
                ? "gato"
                : "cachorro";
            const racaBruta = String(animal.raca || "").trim();
            const raca = racaBruta && racaBruta !== "Não informado"
                ? racaBruta
                : "Raça não informada";
            const temperamento = TP.traduzirTemperamento(animal.temperamento);
            const vida = TP.traduzirExpectativa(animal.expectativaVida);

            pet = await TP.api("/Pets", {
                method: "POST",
                body: {
                    nome: raca.slice(0, 120),
                    especie,
                    raca: raca.slice(0, 100),
                    porte: "medio",
                    energia: "medio",
                    personalidade: temperamento === "Não informado"
                        ? ""
                        : temperamento,
                    descricao: vida
                        ? "Expectativa de vida da raça: " + vida + "."
                        : "",
                    foto_url: animal.imagem || null,
                    responsavelId,
                    disponibilizar: true,
                    codigoCatalogo: chave
                }
            });
        } else {
            return;
        }

        if (pet && typeof pet === "object") {
            pet.codigoCatalogo = pet.codigoCatalogo || chave;
            animal.petId = Number(pet.id);
            animal.status = pet.status || destino;
            animal.adotado = !!pet.adotado;
            animal.codigoCatalogo = pet.codigoCatalogo;
        }

        mesclarPet(pet);
        pintarRaca(item, animal);

        if (Array.isArray(pets)) {
            desenharPets();
            atualizarEstatisticas();
        }

        TP.mensagem(tornarDisponivel
            ? "Raça disponível para adoção."
            : "Raça indisponível para novas solicitações.");
    }

    function cardRaca(animal) {
        const item = TP.animalCard(animal);
        pintarRaca(item, animal);
        return item;
    }

    catalogoPainel = TP.ligarCatalogo({
        grade: "catalogoMediador",
        filtro: "filtroCatalogoMediador",
        botao: "recarregarCatalogoMediador"
    }, cardRaca);

    TP.$("atualizar").addEventListener("click", carregarTudo);

    carregarTudo();
}