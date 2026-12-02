# BACKPACK: AGENT INDEX

Mod anti-inventário infinito (`net.pch91.stationeers.backpack`, **v0.2.1**, `WorkshopHandle` `3370790470`). Requer BepInEx + StationeersLaunchPad. Host e clientes devem rodar a mesma versão em MP.

## Regras vigentes
- **Mochilas, jetpacks, cintos e uniformes:** nunca entram em outro storage (exceto mochila dentro de traje vestido pelo jogador; nunca em traje guardado).
- **Caixotes (`Crate`):** funcionam como baús — aceitam qualquer item (inclusive caixas/pacotes cheios, mochilas, cintos e uniformes), exceto outro caixote dentro de caixote. Lander/rover/crate-mount aceitam caixote cheio.
- **Caixas (`CardboardBox`, `CardboardBoxLarge`):** só entram em storage se vazias (configurável).
- **Pacotes descartáveis (`Pack List`, 9 kits de início):** entram em qualquer storage **mesmo com conteúdo** (não são fabricáveis). Evidência: [audit/pack-producibility.md](audit/pack-producibility.md).
- **Slot reservado:** mochilas e jetpacks (exceto mining backpack) reservam 1 slot exclusivo para cinto.
- **Sem dados de save:** remover o mod não corrompe saves.

## Router (tarefa -> arquivo)

| Tarefa | Ler |
|---|---|
| Instalação, opções do `.cfg` e visão geral | [../README.md](../README.md) |
| Auditoria de todos os prefabs com storage do jogo | [audit/game-storage-audit.md](audit/game-storage-audit.md) |
| Prova de não-fabricação dos 9 pacotes iniciais | [audit/pack-producibility.md](audit/pack-producibility.md) |
| Ferramentas horizontais (`ilspycmd`, `AssetsTools.NET`, LaunchPad) | [../../MODDING-GUIDE.md](../../MODDING-GUIDE.md) |

## Mapa de código
- `BACKPACK.cs`: entrypoint BepInEx, config e logger.
- `patch/BackpackPatch.cs`: regras de storage (`CanEnter`), slot reservado (`Awake`), spawn (`DynamicSpawnData.GetSlotIn`).
- `patch/AuditLog.cs`: log somente leitura de prefabs de storage (`Audit Log`).
- `patch/StaticAttributes.cs`: atributos/estado compartilhados.

## Comando (raiz de `BACKPACK/`)
```powershell
dotnet build BACKPACK.csproj -c Release   # compila + empacota dist/BACKPACK (-p:ModsDir="..." instala)
```
