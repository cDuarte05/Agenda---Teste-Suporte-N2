# KB-006 | Redefinir senha e recuperar acesso
RECUPERACAO_TOKEN_INVALIDO
Busca: esqueci senha credencial recuperar redefinir acesso bloqueado vencido troquei senha

## Solicitar recuperação
Na tela Entrar, clique em Esqueci minha senha. Solicite o link, consulte a caixa de entrada e siga o link mais recente. Ele é de uso único e vale por 15 minutos. Confirme a nova senha e faça login novamente.

## Triagem N2 da redefinição
Confirme data, fuso e ambiente. Um HTTP 202 registra a solicitação. Confira a entrega na caixa de destino e o estado do Worker e do provedor, conforme o ambiente. Nunca solicite a senha ou o link completo. Escale com status HTTP, código e identificador de rastreio sanitizado se um link recém-emitido falhar.
