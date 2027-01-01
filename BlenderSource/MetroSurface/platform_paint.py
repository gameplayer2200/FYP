"""Local sRGB paint specifications for the older pieces on the surface.
Never override an emissive material asset or a finish ID in the shared palette.
The different paint runs are keyed by mesh, including every far variant.
"""

# Original colour -> surface swatch. Only legacy assemblies use these tables.
CAB = {
    '236466':'87453b', '478985':'ae6650', '23333c':'332e38', '34464d':'4a454b',
    'cdcbb3':'bcae92', 'acaa96':'9a8d7b', '687e86':'736e71', '9badac':'998f84',
    '1f5963':'244051', '102f3a':'152434', 'd17638':'ae743f', 'ba8045':'99633b',
    '8bfff3':'86d7ce', '39c2ce':'48899c', 'ff5326':'d5412a', 'e3e3c9':'ccbf9f'
}
ELECTRIC = {
    '286364':'626048', '588a86':'878060', '233039':'363537', '3c4d58':'4b4643',
    '515f65':'655d54', '73858b':'867a6b', '94a5ab':'a69985', 'e7833a':'b08038',
    'b3633a':'965638', 'c9c6b1':'bdaa86', 'e0decd':'d3c6ad'
}
CLOCK = {'277373':'5a5053', '18404a':'38363d', '849697':'7c7374',
         '47565d':'46444e', 'c3945c':'9e7346', 'c3d2c5':'cdc0a7'}
RECORDS = {'335b5e':'51382e', '527879':'795a47', '26353c':'322e32',
           '8b9ca1':'807567', '35626d':'35465a', 'd18045':'9f673d',
           'd7cdb1':'cbbd9e', 'e0d7bb':'d8c9ab'}
PAINT = {
    'ArcadeCabinet': {'277373':'71394a', '18404a':'442837', '2b383e':'382932',
                      '98baaf':'ad7d6e', 'cecdb8':'c2a682', 'da6b36':'b75636',
                      '47565d':'514650', '849697':'836e64', 'b0bfba':'a9957c'},
    'Charger': {'356968':'876337','508a86':'ac8649','40535d':'37353a',
                'e2daba':'bdb29d','71848a':'635f5c','d65e31':'a04329'},
    'Tester': {'356968':'bd8735', '508a86':'856336', '40535d':'41454d',
               'e2daba':'c6c5b6', 'd65e31':'a54d2e'},
    'DiskBackup': {'356968':'374961','304c5c':'364560','d65e31':'a75334'},
    'DiskPhase': {'356968':'483658','40535d':'423849','74dfe3':'768fbe'},
    'PowerAux': {**ELECTRIC, '286364':'4e5965', '588a86':'72808a',
                 '233039':'2e303d', '3c4d58':'343b4c'},
    'PowerRelay': {**ELECTRIC, '286364':'734434','233039':'393338','57baba':'56949a'},
    'TapeCase': {'2e5b60':'405069','44777a':'61718a','2e4149':'2e3543',
                 '849398':'7a7778','566971':'4c5160','d17038':'b47539'},
    'TapeRecorder': {'2e5b60':'8c5032','44777a':'a46a43','2e4149':'353034',
                     '64dfdf':'7faea8','d17038':'b7874d','566971':'584e49'},
    'ScrapRadio': {'2e4149':'4c3433','37474a':'613d36','566971':'514744',
                   '849398':'867361','aebec1':'ac9783'},
    'ScrapMask': {'335354':'55513b','386b6a':'6e694c','34474e':'3f413a',
                  '253336':'302e2a','829399':'817664','85c9c3':'7e9099'},
    'ScrapCamera': {'337475':'6e767b','1c414a':'3c4455','51616a':'404250',
                    '829092':'938b82','df6631':'ae6a3c'},
    'ScrapClock': {'337475':'684135','51616a':'494044','1c414a':'483537',
                   'c0c7b0':'b7a784','e9e6c9':'cbbda0'},
    'ScrapExtinguisher': {'cf4432':'b93a2a','b53b30':'952c25','386b6a':'51463f'},
    'ScrapHorn': {'295d60':'864427','49878a':'ad643b','394952':'393342',
                  'dd7332':'b17735','d3d0b9':'c0b197'},
    'SalvageCore': {'295d60':'45423c','49878a':'746245','296875':'534333',
                    'dd7332':'a0663e','91eee6':'84c6cf'}
}


def repaint(key, data):
    name = key.removesuffix('Far')
    if name.startswith('Cab_'):
        mapping = CAB
    elif name.startswith('Duty'):
        mapping = RECORDS
    elif name.startswith('StationClock'):
        mapping = CLOCK
    else:
        mapping = PAINT.get(name, ELECTRIC if name.startswith('Power') else {})
    if mapping:
        data[2][:] = [mapping.get(c, c) if isinstance(c, str)
                      else (mapping.get(c[0], c[0]), c[1]) for c in data[2]]
    return data
