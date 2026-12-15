# Plano proposto para o assistente de suporte

## Entrega

Adicionar **Ajuda da agenda** com perguntas independentes em português e respostas curtas com fontes. Um erro conhecido pode abrir a ajuda com seu código preenchido. O avaliador pode perguntar “por que meu contato dá conflito mesmo mudando maiúsculas?” ou “o link de cadastro expirou”. Para N2, a resposta deve trazer os passos de triagem e indicar quando escalar. O CRUD e o cadastro ficam independentes do assistente.

## Arquitetura em .NET

1. Versionar a base em Markdown em docs/suporte. Validar o KB-001 existente e documentar link expirado, e-mail indisponível, telefone inválido e sessão expirada. Cada artigo deve ter ID, códigos relacionados, sintomas, passos e condição de escalonamento.
2. Dividir os artigos por seção e indexá-los. Priorizar código de erro exato e usar busca textual para termos conhecidos. Comparar esse resultado com similaridade vetorial para paráfrases. Se a busca híbrida melhorar a recuperação, portar a fusão de rankings do IFConnect. Para esse volume de artigos, manter o índice em memória e reaproveitar um artefato de embeddings versionado pelo modelo e pela versão da base.
3. Implementar POST /api/ajuda/consultas com ASP.NET Core, DTOs em português e clientes HTTP tipados. O backend seleciona até três trechos e pede à Groq uma resposta estruturada. As fontes são montadas pelo backend a partir dos IDs recuperados. Sem evidência suficiente, retornar uma orientação para reformular. Se o provedor falhar ou atingir a cota, apresentar os artigos recuperados. O Compose sobe sem chaves e oferece busca nos artigos.
4. Adicionar um componente Vue/PrimeVue de pergunta, resposta e fontes, com sugestões de dúvidas seguras. Aplicar limite ao tamanho da pergunta e à frequência das consultas. Para a demonstração, usar artigos públicos e exemplos fictícios. Impedir o envio de padrões reconhecíveis de e-mail e telefone e manter contatos, tokens e logs fora do contexto. Registrar latência, códigos de estado e modo de resposta, sem texto da pergunta.
5. Testar o endpoint com provedores simulados, incluindo ausência de fontes, citações inválidas, timeout e HTTP 429. Montar uma avaliação com erros por código, paráfrases em português e perguntas fora de escopo. Comparar acerto da fonte entre busca textual e híbrida. Validar a interface no Compose sem chaves e fazer um teste controlado com provedores habilitados.

## Provedores e reutilização

- Começar com Groq para sintetizar os resultados e busca textual em C#. Usar um modelo leve configurável, com openai/gpt-oss-20b como candidato. Verificar a cota no projeto antes da demonstração. [Limites da Groq](https://console.groq.com/docs/rate-limits)
- Gemini Embedding 2 é candidato ao teste vetorial para perguntas reformuladas. A camada gratuita pode usar conteúdo para melhoria dos produtos. O teste com esse provedor deve usar perguntas fictícias e documentação pública. [Preços e uso de dados do Gemini](https://aistudio.google.com/docs/pricing#gemini-embedding-2)
- O IFConnect já separa recuperação, provedores, montagem do prompt e validação de citações. Reaproveitar os padrões e os cenários de teste em C#. A navegação e as regras de visibilidade de publicações do IFConnect são específicas do portal. [Especificação do IFConnect](https://github.com/cDuarte05/IFConnect/blob/master/docs/agente/spec-rag.md)

Um rascunho de repasse ao N3, preenchido com informações sanitizadas e revisado pelo analista, é a evolução mais próxima da vaga. A criação de contatos em linguagem natural é outro fluxo. Nesse caso, o modelo extrai campos para pré-preencher o formulário, e o usuário revisa antes de salvar pelo CRUD.
