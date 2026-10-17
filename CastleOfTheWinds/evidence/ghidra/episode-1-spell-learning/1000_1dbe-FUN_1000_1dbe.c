// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1000:1dbe; signature and types are provisional.
// Calls: [USER::WINHELP, FUN_1058_1cd2]
// Callers: [CASTSPELLDLGPROC, CREATECHARDLGPROC, REVIEWHISTORYDLGPROC, SPELLMENUDLGPROC, STARTUPWNDPROC, WNDPROC, LEARNSPELLDLGPROC]

void __stdcall16far FUN_1000_1dbe(undefined2 param_1,undefined2 param_2,undefined2 param_3)

{
  char *pcVar1;
  char *pcVar2;
  uint uVar3;
  int iVar4;
  uint uVar5;
  int unaff_BP;
  char *pcVar6;
  char *pcVar7;
  undefined2 unaff_SS;
  char local_104 [256];
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10f8;
  FUN_1058_1cd2(0x100,local_104);
  pcVar6 = (char *)s__castle1_hlp_10f8_012e;
  pcVar7 = local_104;
  uVar3 = 0xffff;
  do {
    if (uVar3 == 0) break;
    uVar3 = uVar3 - 1;
    pcVar1 = pcVar6;
    pcVar6 = pcVar6 + 1;
  } while (*pcVar1 != '\0');
  uVar3 = ~uVar3;
  pcVar6 = pcVar6 + -uVar3;
  iVar4 = -1;
  do {
    if (iVar4 == 0) break;
    iVar4 = iVar4 + -1;
    pcVar1 = pcVar7;
    pcVar7 = pcVar7 + 1;
  } while (*pcVar1 != '\0');
  pcVar7 = pcVar7 + -1;
  for (uVar5 = uVar3 >> 1; uVar5 != 0; uVar5 = uVar5 - 1) {
    pcVar2 = pcVar7;
    pcVar7 = pcVar7 + 2;
    pcVar1 = pcVar6;
    pcVar6 = pcVar6 + 2;
    *(undefined2 *)pcVar2 = *(undefined2 *)pcVar1;
  }
  for (uVar3 = (uint)((uVar3 & 1) != 0); uVar3 != 0; uVar3 = uVar3 - 1) {
    pcVar2 = pcVar7;
    pcVar7 = pcVar7 + 1;
    pcVar1 = pcVar6;
    pcVar6 = pcVar6 + 1;
    *pcVar2 = *pcVar1;
  }
  WINHELP(0x1058,param_1,param_2,param_3,local_104,unaff_SS);
  DAT_10f8_009a = 1;
  return;
}


