using System.Security.Claims;
using Agenda.Api.Infraestrutura;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SkiaSharp;

namespace Agenda.Api.Perfis;

[Authorize, ApiController]
[ResponseCache(NoStore = true)]
public sealed class MidiasController(BancoDaAgenda banco) : ControllerBase
{
    private string UsuarioId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpGet("/api/midias/{id:guid}")]
    public async Task<IActionResult> Obter(Guid id, CancellationToken cancelamento)
    {
        var midia = await banco.Midias.AsNoTracking().SingleOrDefaultAsync(
            m => m.Id == id && m.UsuarioId == UsuarioId, cancelamento);
        if (midia is null) return NotFound();

        Response.Headers["X-Content-Type-Options"] = "nosniff";
        return File(midia.Dados, midia.Tipo);
    }

    [HttpPut("/api/perfil/avatar")]
    [RequestSizeLimit(170_000), RequestFormLimits(MultipartBodyLengthLimit = 170_000)]
    public Task<IActionResult> SalvarAvatar(IFormFile arquivo, CancellationToken cancelamento) =>
        Salvar(arquivo, "avatar", null, 256, 50_000, cancelamento);

    [HttpPut("/api/perfil/papel-de-parede")]
    [RequestSizeLimit(170_000), RequestFormLimits(MultipartBodyLengthLimit = 170_000)]
    public Task<IActionResult> SalvarPapelDeParede(IFormFile arquivo, CancellationToken cancelamento) =>
        Salvar(arquivo, "papel", null, 1280, 150_000, cancelamento);

    [HttpPut("/api/contatos/{contatoId:guid}/avatar")]
    [RequestSizeLimit(170_000), RequestFormLimits(MultipartBodyLengthLimit = 170_000)]
    public Task<IActionResult> SalvarAvatarDeContato(Guid contatoId, IFormFile arquivo, CancellationToken cancelamento) =>
        Salvar(arquivo, "contato", contatoId, 256, 50_000, cancelamento);

    [HttpDelete("/api/perfil/avatar")]
    public Task<IActionResult> RemoverAvatar(CancellationToken cancelamento) => Remover("avatar", null, cancelamento);
    [HttpDelete("/api/perfil/papel-de-parede")]
    public Task<IActionResult> RemoverPapelDeParede(CancellationToken cancelamento) => Remover("papel", null, cancelamento);
    [HttpDelete("/api/contatos/{contatoId:guid}/avatar")]
    public Task<IActionResult> RemoverAvatarDeContato(Guid contatoId, CancellationToken cancelamento) =>
        Remover("contato", contatoId, cancelamento);

    private IQueryable<MidiaDaAgenda> DaFinalidade(string finalidade, Guid? contatoId) =>
        banco.Midias.Where(m => m.UsuarioId == UsuarioId && m.Finalidade == finalidade && m.ContatoId == contatoId);

    private Task<bool> PossuiContato(Guid id, CancellationToken cancelamento) =>
        banco.Contatos.AnyAsync(c => c.ProprietarioId == UsuarioId && c.Id == id, cancelamento);

    private async Task<IActionResult> Remover(string finalidade, Guid? contatoId, CancellationToken cancelamento)
    {
        if (contatoId is Guid id && !await PossuiContato(id, cancelamento)) return NotFound();
        await DaFinalidade(finalidade, contatoId).ExecuteDeleteAsync(cancelamento);
        return NoContent();
    }

    private async Task<IActionResult> Salvar(IFormFile arquivo, string finalidade, Guid? contatoId,
        int dimensao, int limite, CancellationToken cancelamento)
    {
        if (arquivo.Length is 0 || arquivo.Length > limite)
            return Problem(title: $"A imagem deve ter até {limite / 1000} KB.", statusCode: 400);

        using var conteudo = new MemoryStream();
        await arquivo.CopyToAsync(conteudo, cancelamento);
        conteudo.Position = 0;
        using var codec = SKCodec.Create(conteudo);
        if (codec is null)
            return Problem(title: "O arquivo não contém uma imagem válida.", statusCode: 400);
        var tipo = codec.EncodedFormat switch
        {
            SKEncodedImageFormat.Jpeg => "image/jpeg",
            SKEncodedImageFormat.Webp => "image/webp",
            _ => null
        };
        if (tipo is null || codec.Info.Width > dimensao || codec.Info.Height > dimensao || codec.FrameCount > 1)
            return Problem(title: $"Use JPEG ou WebP de até {dimensao} px, sem animação.", statusCode: 400);
        using var bitmap = new SKBitmap(codec.Info);
        if (codec.GetPixels(bitmap.Info, bitmap.GetPixels()) != SKCodecResult.Success)
            return Problem(title: "O arquivo não contém uma imagem completa.", statusCode: 400);

        await using var transacao = await banco.Database.BeginTransactionAsync(cancelamento);
        if (contatoId is Guid id && !await PossuiContato(id, cancelamento)) return NotFound();
        await DaFinalidade(finalidade, contatoId).ExecuteDeleteAsync(cancelamento);
        var midia = new MidiaDaAgenda { UsuarioId = UsuarioId, ContatoId = contatoId,
            Finalidade = finalidade, Tipo = tipo, Dados = conteudo.ToArray() };
        banco.Midias.Add(midia);
        await banco.SaveChangesAsync(cancelamento);
        await transacao.CommitAsync(cancelamento);
        return Ok(new { midia.Id });
    }
}
