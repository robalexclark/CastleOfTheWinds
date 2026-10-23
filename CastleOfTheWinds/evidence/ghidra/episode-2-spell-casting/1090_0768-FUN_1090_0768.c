// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1090:0768; signature and types are provisional.
// Calls: []
// Callers: [CASTSPELLDLGPROC]

int __stdcall16far FUN_1090_0768(int param_1,int param_2)

{
  int iVar1;
  int iVar2;
  int iVar3;
  
  iVar2 = -1;
  iVar3 = 0x558;
  iVar1 = 0;
  while ((((*(char *)(iVar3 + 5) != (char)param_2 || (*(char *)(iVar3 + 4) == -1)) ||
          (*(char *)(iVar3 + 4) == -2)) || (iVar2 = iVar2 + 1, param_1 != iVar2))) {
    iVar3 = iVar3 + 0xc;
    iVar1 = iVar1 + 1;
    if (0x1f < iVar1) {
      return param_2;
    }
  }
  return iVar1;
}


