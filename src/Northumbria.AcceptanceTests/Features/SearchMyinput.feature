@search
Feature: Search
  As a member of the public visiting the Northumbria Healthcare website
  I want to search for information on a topic
  So that I can see the results returned by the search, open them and move through them

  Background:
    Given I am on the Northumbria Healthcare home page

  @regression
  Scenario Outline: TC1 - Searching for a patient topic shows relevant results
    When I enter "<keyword>" in the search box
    And I perform the search from the page
    Then the Search Results section shows the page and file counts with results relevant to "<keyword>"

    Examples:
      | keyword        |
      | GP Appointment |
      | Prescriptions  |
      | Pharmacy       |

  Scenario Outline: TC2 - Searching with a meaningless word or no keyword returns no results
    When I enter "<keyword>" in the search box
    And I perform the search from the page
    Then no search results are listed

    Examples:
      | case             | keyword  |
      | meaningless word | zzqxjvbn |
      | empty keyword    |          |

  @regression
  Scenario Outline: TC3 - Pages load from the search result links
    When I search for "<keyword>"
    And I navigate through representative pages of the search results
    Then every page opened has a title matching its result link

    Examples:
      | keyword        |
      | Prescriptions  |
      | GP Appointment |

  Scenario Outline: TC4 - Files load from the search result links
    When I search for "<keyword>"
    And I navigate through representative files of the search results
    Then every file opened loads successfully

    Examples:
      | keyword        |
      | GP Appointment |
      | Pharmacy       |

  @regression
  Scenario Outline: TC5 - A search result link responds successfully through the API
    When I search for "<keyword>"
    And I request the first search result link through the API
    Then the search result link responds successfully

    Examples:
      | keyword       |
      | Prescriptions |

  Scenario Outline: TC6 - Pagination of page results with the arrows and intermediate page numbers
    When I search for "<keyword>"
    And I use the page numbers and arrows on the page results
    Then the selected page is highlighted with its own results

    Examples:
      | keyword        |
      | GP Appointment |

  Scenario Outline: TC7 - Pagination of file results with the arrows and intermediate page numbers
    When I search for "<keyword>"
    And I use the page numbers and arrows on the file results
    Then the selected page is highlighted with its own results

    Examples:
      | keyword        |
      | GP Appointment |

  Scenario Outline: TC8 - The arrows are disabled on the first and last pages
    When I search for "<keyword>"
    And I go from the first to the last page of the <type> results
    Then the previous arrow is disabled on the first page and the next arrow on the last page

    Examples:
      | keyword        | type |
      | GP Appointment | page |
      | GP Appointment | file |

  @demo
  Scenario: TC9 - Opening the About us link - incorrect XPath
    When I open the About us link
    Then the "About us" page is displayed
