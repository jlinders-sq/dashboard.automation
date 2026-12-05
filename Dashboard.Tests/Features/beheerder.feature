  # language: nl
Functionaliteit: Consultantgegevens beheren als beheerder

Achtergrond:
    Gegeven ik ben ingelogd als beheerder en heb het beheerscherm consultant geopend

Scenario: TC-01: beheerder kan gegevens van een consultant bekijken
    Als ik een consultant selecteer
    Dan zie ik de volledige naam, gebruikersnaam, werkdagen en locatie van de consultant

Scenario: TC-02: beheerder kan gegevens van een consultant wijzigen
    Als ik een consultant selecteer
    En ik de contactgegevens en werkdagen van de consultant wijzig
    En ik sla de consultantgegevens op
    Dan zijn de consultantgegevens gewijzigd in de database

Scenario: TC-03: beheerder kan de functie van een consultant wijzigen
    Als ik een consultant selecteer
    En ik wijzig de functie van de consultant naar "beheerder"
    En ik sla de consultantgegevens op
    Dan is de functie van de consultant gewijzigd in de database

Scenario: TC-04: beheerder kan de werklocatie van een consultant wijzigen
    Als ik een consultant selecteer
    En ik wijzig de locatie van de consultant
    En ik sla de consultantgegevens op
    Dan is de werklocatie van de consultant gewijzigd in de database

Scenario: TC-05: beheerder kan de gegevens van een locatie wijzigen
    Als ik een locatie selecteer
    En ik wijzig de adresgegevens van de locatie
    En ik sla de locatiegegevens op
    Dan zijn de adresgegevens van de locatie gewijzigd in de database
Scenario: TC-06: beheerder kan het opslaan van de locatie annuleren
    Als ik een locatie selecteer
    En ik wijzig de adresgegevens van de locatie
    En ik annuleer het opslaan van de locatiegegevens
    Dan zijn de gegevens van de locatie niet gewijzigd in de database
