param(
    [uri]$BaseUrl = 'http://localhost:8080'
)

$ErrorActionPreference = 'Stop'
if (!$BaseUrl.IsLoopback) { throw 'Use o endereço local do Compose.' }
$origem = $BaseUrl.GetLeftPart([UriPartial]::Authority)
$null = Invoke-RestMethod "$origem/health/ready" -SessionVariable agenda
$csrf = (Invoke-RestMethod "$origem/api/sessao/token" -WebSession $agenda).token
$null = Invoke-RestMethod "$origem/api/sessao/entrar" -Method Post -WebSession $agenda -Headers @{
    'X-CSRF-TOKEN' = $csrf
} -ContentType 'application/json' -Body '{"email":"analista@example.com","senha":"Agenda-N2!2026"}'

$csrf = (Invoke-RestMethod "$origem/api/sessao/token" -WebSession $agenda).token
$casos = @(
    @{ pergunta = 'EMAIL_JA_CADASTRADO'; esperado = 'kb-001'; modo = 'codigo' }
    @{ pergunta = 'Como usar telefone internacional com DDI?'; esperado = 'kb-004' }
    @{ pergunta = 'Como trocar o papel de parede?'; esperado = 'kb-007' }
    @{ pergunta = 'Qual é a capital do Canadá?'; esperado = ''; modo = 'textual' }
)
foreach ($caso in $casos) {
    $corpo = @{ pergunta = $caso.pergunta } | ConvertTo-Json -Compress
    $resultado = Invoke-RestMethod "$origem/api/ajuda/consultas" -Method Post -WebSession $agenda -Headers @{
        'X-CSRF-TOKEN' = $csrf
    } -ContentType 'application/json' -Body $corpo
    $ids = @($resultado.fontes | ForEach-Object { $_.id })
    Write-Output ""
    Write-Output $caso.pergunta
    Write-Output "  Recuperação $($resultado.recuperacao) | resposta $($resultado.modo)"
    Write-Output "  Fontes $($ids -join ', ')"
    Write-Output "  $($resultado.resposta)"
    if ($caso.modo -and $resultado.recuperacao -ne $caso.modo) {
        throw "Modo de recuperação inesperado para $($caso.pergunta)."
    }
    if ($caso.esperado -and !($ids | Where-Object { $_.StartsWith($caso.esperado) })) {
        throw "A fonte esperada $($caso.esperado) ficou ausente."
    }
    if (!$caso.esperado -and $resultado.modo -ne 'sem-fontes') {
        throw 'Uma pergunta fora do escopo recebeu uma resposta fundamentada indevidamente.'
    }
}

$null = Invoke-RestMethod "$origem/api/sessao/sair" -Method Post -WebSession $agenda -Headers @{
    'X-CSRF-TOKEN' = $csrf
}
