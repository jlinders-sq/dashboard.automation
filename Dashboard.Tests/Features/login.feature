 # language: nl
  Functionaliteit: Loginpagina - functionele testcases

  Achtergrond:
  Gegeven ik ben op de loginpagina


@smoke
  Scenario: TC-01: succesvol inloggen met geldige gegevens
  Gegeven ik beschik over geldige cliëntgegevens
  Als ik inlog met mijn gebruikersnaam en wachtwoord
  Dan word ik ingelogd en ga ik naar het dashboard

  Scenario: TC-02: wachtwoord is gemaskeerd
  Als ik een wachtwoord invul
  Dan wordt het wachtwoord gemaskeerd weergegeven

@smoke
  Scenario: TC-04: verkeerd wachtwoord
  Gegeven ik beschik over geldige cliëntgegevens
  Als ik met een verkeerd wachtwoord probeer in te loggen
  Dan zie ik een generieke foutmelding
  En blijf ik uitgelogd

  Scenario: TC-05: onbekende gebruikersnaam geeft dezelfde generieke melding
  Gegeven ik heb de foutmelding gezien na een poging met een bestaande gebruikersnaam en verkeerd wachtwoord
  Als ik daarna met een onbekende gebruikersnaam probeer in te loggen
  Dan is de foutmelding hetzelfde
  En blijf ik uitgelogd

  Scenario: TC-06: beide velden leeg
  Als ik het formulier leeg verstuur
  Dan wordt aangegeven dat de gebruikersnaam verplicht is
  En blijf ik uitgelogd
