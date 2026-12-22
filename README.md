# WelHub 2.0 beta 14

Painel para Windows x64 que reúne gerenciadores de periféricos, widgets, histórico local de bateria, diagnóstico USB e ferramentas de áudio e mouse.

## Compilar e testar

Use Windows 10 ou 11 x64 com .NET Framework 4.8 e Windows SDK 10 ou 11 com UnionMetadata e Windows.winmd. Abra o PowerShell na raiz do projeto e execute

```powershell
.\Compilar.cmd
.\Render.cmd
.\Render.exe
```

Abra WelHub.exe para usar o painel. Os testes de cálculo e renderização usam dados simulados. A disponibilidade de carga e conexão depende do dispositivo e do driver. O histórico fica em %LOCALAPPDATA%\WelHub\BatteryHistory.

## Ferramentas

O conversor preserva a distância física de uma volta de 360° em mira livre, sem aceleração ou zoom. Informe o DPI de origem e destino. Confira o resultado no jogo com uma régua. Para jogos sem coeficiente validado, meça uma volta completa com a sensibilidade atual e use a calibração manual. O eDPI só é comparável na mesma escala de sensibilidade.

Referências para sensibilidade e calibração

- [KovaaK Sensitivity Matcher](https://www.kovaak.com/sensitivity-matcher/)
- [K-All](https://k-all.co.kr/en/calculator/sensitivity)
- [Battlefield 6](https://sensswap.com/warzone-to-battlefield-6-sensitivity/)

A compilação pública permite editar e salvar perfis. Para aplicar filtros ao áudio, configure o [Equalizer APO](https://sourceforge.net/projects/equalizerapo/) separadamente. O repositório não distribui o motor nem os aplicativos dos fabricantes.
