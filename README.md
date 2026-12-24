# WelHub 2.0 · Beta 18

**Um painel para acompanhar seus periféricos no Windows.** Consulte a bateria sem abrir cada gerenciador, fixe um widget na área de trabalho e teste mouse, teclado, controle e áudio.

[Baixar para Windows x64](https://github.com/welbmb-collab/WelHub/releases/tag/v2.0-beta18) · [Relatar um problema](https://github.com/welbmb-collab/WelHub/issues)

![Painel do WelHub no tema Black Gold](painel.png)

## Primeiros passos

1. Baixe o arquivo **WelHub-2.0-beta18.zip** na seção Releases e extraia em uma pasta com permissão de escrita.
2. Abra **WelHub.exe** e escolha **Adicionar dispositivo**. A leitura disponível depende do modelo, da conexão e do driver.
3. Em **Diagnóstico**, associe o dispositivo USB se houver ambiguidade. Em **Widgets**, escolha o modelo e os periféricos.

## Galeria

As imagens foram geradas pelo próprio WelHub com dados de demonstração.

| Histórico de bateria | Widgets na área de trabalho |
| --- | --- |
| ![Gráfico de bateria](baterias.png) | ![Modelos do widget](widgets-preview.png) |
| **Polling rate do mouse** | **Teclas simultâneas** |
| ![Teste de mouse](mouse.png) | ![Teste de teclado](teclado.png) |
| **Estéreo e microfone** | **Conversão de sensibilidade e FOV** |
| ![Canais e nível do microfone](audio.png) | ![Conversor de sensibilidade](sensibilidade.png) |

## Atualizações

A partir da beta 18, o WelHub consulta as 30 versões mais recentes do repositório ao iniciar. Em **Configurações → Atualizações**, desative a consulta ou escolha **Verificar agora**. A instalação exige confirmação. O programa compara o SHA-256 do ZIP com o informado pelo GitHub e substitui somente o executável, mantendo uma cópia .bak. Encerre o WelHub pela bandeja e abra novamente. Histórico e preferências ficam na pasta local do usuário.

Para publicar uma beta compatível, use uma tag como `v2.0-beta19` e um anexo `WelHub-2.0-beta19.zip` com `WelHub.exe` na raiz. O verificador acompanha a série 2.0 beta.

## Compilar e testar

Use Windows 10 ou 11 x64 com .NET Framework 4.8 e Windows SDK 10 ou 11 com UnionMetadata e Windows.winmd. Abra o PowerShell na raiz do projeto e execute

```powershell
.\Compilar.cmd
.\Render.cmd
.\Render.exe
```

Abra WelHub.exe para usar o painel. Os testes de cálculo e renderização usam dados simulados. A disponibilidade de carga e conexão depende do dispositivo e do driver. O histórico fica em %LOCALAPPDATA%\WelHub\BatteryHistory.

## Ferramentas

O conversor preserva a distância física de uma volta de 360° em mira livre, sem aceleração ou zoom. Informe jogo, sensibilidade e FOV de origem e escolha o destino. O DPI é mantido. O FOV considera a base horizontal indicada na tela. Valores são estimativas, especialmente em jogos com limites ou escala própria. Confira o resultado no jogo com uma régua. Para jogos sem coeficiente validado, meça uma volta completa com a sensibilidade atual e use a calibração manual. O eDPI só é comparável na mesma escala de sensibilidade.

Referências para sensibilidade e calibração

- [KovaaK Sensitivity Matcher](https://www.kovaak.com/sensitivity-matcher/)
- [K-All](https://k-all.co.kr/en/calculator/sensitivity)
- [Battlefield 6](https://sensswap.com/warzone-to-battlefield-6-sensitivity/)

- [Referência de FOV](https://keymap.io/fov-converter/)

## Beta 16 — conexão e bateria

O painel, os widgets, o histórico e a bandeja consultam a mesma regra de validade da bateria. USB indica ligação reconhecida pelo Windows, RX indica receptor com leitura ativa e BT indica a associação Bluetooth. O símbolo vermelho indica ausência ou repouso detectado. O traço indica que não há evidência suficiente. Adaptadores proprietários podem ocultar o estado real. Em caso de ambiguidade use Diagnóstico > Associar.

A carga expira após 60 segundos sem atualização ou 30 segundos para o controle monitorado. Para testar, mantenha o receptor ligado, desligue o controle, conecte por cabo de dados, volte ao receptor e compare painel e widget. Confira o valor no app do fabricante. Dados de carga dependem do protocolo do dispositivo.

Os gerenciadores devem ser executáveis .exe em unidades locais. Use acesso normal sempre que possível. A opção de elevação continua disponível. A revisão incluiu carregamento de bibliotecas do Windows, validação do caminho de abertura e descarte de leituras antigas. Não houve auditoria externa nem assinatura digital.

## Diagnóstico na beta 17

- Mouse — clique em Medir por 10 segundos e mova o mouse continuamente. O teste usa o primeiro mouse que enviar movimento e mede eventos entregues ao Windows em janelas de aproximadamente 250 ms. O resultado depende da velocidade do movimento e do processamento do PC. Não indica necessariamente a frequência nominal do dispositivo.
- Teclado — inicie o teste e segure combinações como W + Shift + Espaço. Compare as teclas exibidas com as pressionadas. Repetições não aumentam o total. Esc encerra. O Windows pode reservar algumas combinações. A ausência de eventos não permite determinar sozinha a causa de uma falha.
- Áudio — selecione Esquerdo ou Direito com volume baixo. Use Testar microfone para conferir o nível e o pico por até 20 segundos. Usa os dispositivos padrão, sem gravação em disco ou retorno nos fones. O pico é relativo à amplitude digital máxima.
- Mudar de página ou tirar o foco interrompe o teste em andamento.

