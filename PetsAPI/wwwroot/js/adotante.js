if (TP.proteger("adotante")) {
    iniciarAdotante();
}

function iniciarAdotante() {
    function cardAdocao(pet) {
        const item = TP.petCard(pet);
        const id = Number(pet.id);

        if (
            Number.isInteger(id) && id > 0 &&
            !pet.adotado &&
            TP.status(pet) === "disponivel"
        ) {
            TP.acoes(item).append(TP.botao("Solicitar adoção", async () => {
                const motivacao = await TP.pedirTexto({
                    titulo: "Solicitar adoção",
                    mensagem: "Conte por que você gostaria de adotar este animal.",
                    rotulo: "Por que você gostaria de adotar este animal?",
                    placeholder: "Escreva sua motivação",
                    confirmar: "Enviar solicitação",
                    maxLength: 2000
                });

                if (motivacao === null) return;

                await TP.api("/Adocao", {
                    method: "POST",
                    body: {
                        petId: id,
                        motivacao: motivacao.trim() || null
                    }
                });

                TP.mensagem("Solicitação enviada ao mediador.");
                await carregarSolicitacoes();
            }, "btn-laranja"));
        }

        return item;
    }

    function carregarSolicitacoes() {
        return TP.carregar(
            "solicitacoes",
            "/Adocao/minhas",
            item => TP.card(
                item.nomePet || item.pet?.nome || "Solicitacao",
                [
                    "Status: " + item.status,
                    item.motivacao,
                    item.observacao
                ],
                item.fotoPet || item.pet?.foto_url
            )
        );
    }

    TP.carregar(
        "pets",
        "/Pets/disponiveis",
        cardAdocao,
        false
    );

    carregarSolicitacoes();

    TP.formulario("matchingForm", async dados => {
        await TP.carregar(
            "matching",
            "/Pets/matching?energia=" +
                encodeURIComponent(dados.get("energia")),
            cardAdocao,
            false,
            "Nenhum animal disponível com essa energia. Tente outro nível."
        );
    });

    function cardCatalogo(animal) {
        const item = TP.animalCard(animal);
        const petId = Number(animal.petId);
        const disponivel = Number.isInteger(petId) &&
            petId > 0 &&
            !animal.adotado &&
            TP.status(animal) === "disponivel";
        const corpo = item.querySelector(".card-corpo");
        const lugar = document.createElement("div");
        lugar.className = "selo-raca";
        lugar.append(TP.seloStatus(
            disponivel ? "disponivel" : "indisponivel"
        ));
        corpo.append(lugar);

        const botao = TP.elemento(
            "button",
            "Solicitar adoção",
            "btn-laranja"
        );
        botao.type = "button";
        botao.disabled = !disponivel;

        if (disponivel) {
            botao.addEventListener("click", async () => {
                const motivacao = await TP.pedirTexto({
                    titulo: "Solicitar adoção",
                    mensagem: "Conte por que você gostaria de adotar este animal.",
                    rotulo: "Por que você gostaria de adotar este animal?",
                    placeholder: "Escreva sua motivação",
                    confirmar: "Enviar solicitação",
                    maxLength: 2000
                });

                if (motivacao === null) return;

                botao.disabled = true;

                try {
                    await TP.api("/Adocao", {
                        method: "POST",
                        body: {
                            petId,
                            motivacao: motivacao.trim() || null
                        }
                    });

                    TP.mensagem("Solicitação enviada ao mediador.");
                    await carregarSolicitacoes();
                } catch (erro) {
                    TP.mensagem(erro.message, true);
                } finally {
                    botao.disabled = false;
                }
            });
        }

        TP.acoes(item).append(botao);
        return item;
    }

    TP.ligarCatalogo({
        grade: "catalogo",
        filtro: "filtroCatalogo",
        botao: "recarregarCatalogo"
    }, cardCatalogo);

    TP.formulario("depoimentoForm", async (dados, form) => {
        await TP.api("/Depoimentos", {
            method: "POST",
            body: {
                comentario: dados.get("comentario").trim(),
                avaliacao: Number(dados.get("avaliacao"))
            }
        });

        form.reset();

        TP.mensagem("Depoimento enviado para avaliacao.");
    });
}