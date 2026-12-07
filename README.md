# MVN STUDIO
Criador de visual novels para celular (.NET MAUI / Android).

- Projetos, programação visual por blocos, importação de sprites, cenários e sons
- Teste dentro do app, exporta HTML (.zip) e arquivo próprio `.mvn`

## Formato .mvn (zip)
```
code.json
assets/
  chars/
  bg/
sounds/
```

## Build
Cada push na `main` roda o workflow e publica o APK em **Releases** (e em Actions > Artifacts).
